using System;
using System.Threading;
using System.Windows.Input;
using System.Windows.Forms;
using Newtonsoft.Json;
using _4RTools.Utils;

namespace _4RTools.Model
{
    public class AutoRefreshSpammer : Action
    {
        private _4RThread thread;
        public string ActionName { get; set; }
        public int RefreshDelay { get; set; } = 5; // segundos
        public Keys RefreshKey { get; set; }

        public AutoRefreshSpammer(string actionName)
        {
            this.ActionName = actionName;
        }

        public void Start()
        {
            Stop();
            if (!AppState.IsOn) return;

            Client roClient = ClientSingleton.GetClient();
            if (roClient != null)
            {
                int delayMs = (RefreshDelay <= 0 ? 1 : RefreshDelay) * 1000;
                this.thread = new _4RThread(_ => AutorefreshThreadExecution(roClient, delayMs));
                _4RThread.Start(this.thread);
            }
        }

        private int AutorefreshThreadExecution(Client roClient, int delay)
        {
            try
            {
                if (!AppState.IsOn)
                {
                    Thread.Sleep(25);
                    return 0;
                }

                if (roClient?.process == null || roClient.process.HasExited)
                {
                    Thread.Sleep(250);
                    return 0;
                }

                if (RefreshKey != Keys.None &&
                    !Keyboard.IsKeyDown(Key.LMenu) && !Keyboard.IsKeyDown(Key.RMenu))
                {
                    IntPtr h = roClient.process.MainWindowHandle;
                    Interop.PostMessage(h, Constants.WM_KEYDOWN_MSG_ID, RefreshKey, 0);
                    Thread.Sleep(1);
                    Interop.PostMessage(h, Constants.WM_KEYUP_MSG_ID, RefreshKey, 0);
                }

                Thread.Sleep(delay);
                return 0;
            }
            catch
            {
                Thread.Sleep(50);
                return 0;
            }
        }

        public void Stop()
        {
            _4RThread.Stop(this.thread);
            this.thread = null;
        }

        public string GetConfiguration() => JsonConvert.SerializeObject(this);
        public string GetActionName() => this.ActionName;
    }
}
