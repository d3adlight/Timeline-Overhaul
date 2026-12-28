using BoneLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Timeline.Logging;
using Timeline.Menu;
using Timeline.Settings;
using Timeline.WorldRecording;
using Timeline.WorldRecording.Utils;
using UnityEngine;
using UnityEngine.Networking;

namespace Timeline.Updates
{
    // Looks on GitHub for a newer version, once each time the game starts. The new file is used from the next start on.
    public static class Updater
    {
        enum State { Idle, Checking, Reading, Available, Downloading, Installing, Installed }

        public static string Status { get; private set; } = "Not checked yet";
        public static bool CanInstall => state == State.Available && HelperMethods.IsAndroid();

        static State state = State.Idle;
        static string modPath;
        static float wait = 5f;
        static bool checkedOnce = false;
        static bool asked = false;
        static bool install = false;

        static UnityWebRequest request;
        static Task<Release> reading;
        static Task installing;
        static Release release;

        public static void Start(string location) {
            modPath = location;
        }

        public static void CheckNow() {
            if (state == State.Idle || state == State.Available) {
                asked = true;
                Check();
            }
        }

        public static void InstallNow() {
            if (CanInstall) {
                install = true;
                Status = "Starting...";
            }
        }

        public static void Update() {
            try {
                Step();
            }
            catch (Exception ex) {
                Fail(ex);
            }
        }

        static void Step() {
            switch (state) {
                case State.Idle:
                    if (!checkedOnce && GlobalSettings.checkForUpdates && (wait -= Time.unscaledDeltaTime) <= 0f) {
                        Check();
                    }
                    break;

                case State.Checking:
                    if (request.isDone) {
                        string json = Finish().text;
                        CloseRequest();
                        reading = Task.Run(() => UpdateFile.Read(json));
                        state = State.Reading;
                    }
                    break;

                case State.Reading:
                    if (reading.IsCompleted) {
                        release = reading.GetAwaiter().GetResult();
                        Compare();
                    }
                    break;

                case State.Available:
                    // Not in the middle of a take, or while someone is filming.
                    if ((install || GlobalSettings.installUpdates) && CanInstall && !Busy()) {
                        install = false;
                        Send(release.url, 180);
                        state = State.Downloading;
                        Status = "Downloading " + release.version;
                    }
                    break;

                case State.Downloading:
                    if (request.isDone && !Busy()) {
                        byte[] data = Copy(Finish().data);
                        CloseRequest();

                        Release wanted = release;
                        string path = FindMod();
                        installing = Task.Run(() => UpdateFile.Install(data, wanted, path));
                        state = State.Installing;
                        Status = "Installing " + release.version;
                    }
                    break;

                case State.Installing:
                    if (installing.IsCompleted) {
                        installing.GetAwaiter().GetResult();
                        state = State.Installed;
                        Status = release.version + " is in. Restart the game";
                        TimelineLogger.Msg("Update: " + release.version + " installed, it starts with the next game");
                        BonemenuHandler.Notify("Timeline updated", "Version " + release.version + " starts the next time you open the game.");
                    }
                    break;
            }
        }

        static bool Busy() {
            return RecordingUtils.Counting || WorldPlayer.recording || WorldPlayer.playing;
        }

        static void Check() {
            checkedOnce = true;
            Send(UpdateFile.Latest, 20);
            state = State.Checking;
            Status = "Checking...";
        }

        static void Compare() {
            if (!UpdateFile.IsNewer(release.version, TimelineModInfo.VERSION)) {
                state = State.Idle;
                Status = "You have the newest version";
                TimelineLogger.Msg("Update: none, " + release.version + " is the newest");
            }
            else {
                state = State.Available;
                Status = release.version + " is out";
                TimelineLogger.Msg("Update: " + release.version + " is out");

                if (!CanInstall) {
                    BonemenuHandler.Notify("Timeline " + release.version + " is out", "Get it from the Timeline Overhaul website.");
                }
                else if (!GlobalSettings.installUpdates) {
                    BonemenuHandler.Notify("Timeline " + release.version + " is out", "Install it under Timeline > Settings > Updates.");
                }
            }
            asked = false;
        }

        static void Send(string url, int seconds) {
            CloseRequest();
            request = UnityWebRequest.Get(url);
            request.timeout = seconds;
            request.SendWebRequest();
        }

        static DownloadHandler Finish() {
            if (request.responseCode != 200 || !string.IsNullOrEmpty(request.error)) {
                throw new IOException(request.responseCode == 0 ? "no connection" : "GitHub answered " + request.responseCode);
            }
            return request.downloadHandler;
        }

        static byte[] Copy(Il2CppStructArray<byte> from) {
            byte[] data = new byte[from.Length];
            // The bytes of an array come after its four pointers.
            Marshal.Copy(from.Pointer + 4 * IntPtr.Size, data, 0, data.Length);
            return data;
        }

        static void CloseRequest() {
            if (request != null) {
                request.Dispose();
                request = null;
            }
        }

        static string FindMod() {
            if (!string.IsNullOrEmpty(modPath) && File.Exists(modPath)) {
                return modPath;
            }
            string usual = Path.Combine(MelonLoader.Utils.MelonEnvironment.ModsDirectory, "TimelineOverhaul.dll");
            if (File.Exists(usual)) {
                return usual;
            }
            throw new FileNotFoundException("the mod file was not found");
        }

        static void Fail(Exception ex) {
            bool tell = asked || state >= State.Downloading;
            string why = ex is IOException || ex is InvalidDataException ? ex.Message : "something went wrong";

            // Trying again takes a press, so this can not go on forever.
            state = State.Idle;
            install = false;
            asked = false;
            checkedOnce = true;
            Status = "Failed: " + why;
            TimelineLogger.Msg("Update: failed, " + ex);

            try {
                CloseRequest();
            }
            catch (Exception) {
                request = null;
            }
            if (tell) {
                BonemenuHandler.Notify("Timeline was not updated", "Your version still works. " + why);
            }
        }
    }
}
