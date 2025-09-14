using _4RTools.Utils;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Input;

namespace _4RTools.Model
{
    public class StatusRecovery : Action
    {
        public static string ACTION_NAME_STATUS_AUTOBUFF = "StatusRecovery";

        private _4RThread thread;
        public Dictionary<EffectStatusIDs, Key> buffMapping = new Dictionary<EffectStatusIDs, Key>();
        public int delay { get; set; } = 150; // ms
        public bool autoStand { get; set; } = false;

        public string GetActionName() => ACTION_NAME_STATUS_AUTOBUFF;

        public _4RThread RestoreStatusThread(Client c)
        {
            return new _4RThread(_ =>
            {
                try
                {
                    if (!AppState.IsOn)
                    {
                        Thread.Sleep(25);
                        return 0;
                    }

                    if (c?.process == null || c.process.HasExited)
                    {
                        Thread.Sleep(250);
                        return 0;
                    }

                    for (int i = 0; i < Constants.MAX_BUFF_LIST_INDEX_SIZE; i++)
                    {
                        uint currentStatus = c.CurrentBuffStatusCode(i);
                        if (!Enum.IsDefined(typeof(EffectStatusIDs), currentStatus)) continue;

                        var status = (EffectStatusIDs)currentStatus;

                        if (buffMapping.ContainsKey(status))
                        {
                            useStatusRecovery(buffMapping[status]);
                            Thread.Sleep(5);
                        }

                        if (this.autoStand && status == EffectStatusIDs.EFST_SIT)
                        {
                            useStatusRecovery(Key.Insert);
                            Thread.Sleep(5);
                        }
                    }

                    Thread.Sleep(Math.Max(10, this.delay));
                    return 0;
                }
                catch
                {
                    Thread.Sleep(50);
                    return 0;
                }
            });
        }

        public string GetConfiguration() => JsonConvert.SerializeObject(this);

        public void Start()
        {
            Stop();
            if (!AppState.IsOn) return;

            Client roClient = ClientSingleton.GetClient();
            if (roClient != null)
            {
                this.thread = RestoreStatusThread(roClient);
                _4RThread.Start(this.thread);
            }
        }

        public void AddKeyToBuff(EffectStatusIDs status, Key key)
        {
            if (buffMapping.ContainsKey(status)) buffMapping.Remove(status);
            if (FormUtils.IsValidKey(key)) buffMapping.Add(status, key);
        }

        public void Stop()
        {
            _4RThread.Stop(this.thread);
            this.thread = null;
        }

        private void useStatusRecovery(Key key)
        {
            if (key == Key.None) return;
            if (Keyboard.IsKeyDown(Key.LMenu) || Keyboard.IsKeyDown(Key.RMenu)) return;

            var client = ClientSingleton.GetClient();
            if (client?.process == null || client.process.HasExited) return;

            Keys k = (Keys)Enum.Parse(typeof(Keys), key.ToString());
            IntPtr h = client.process.MainWindowHandle;

            Interop.PostMessage(h, Constants.WM_KEYDOWN_MSG_ID, k, 0);
            Thread.Sleep(1);
            Interop.PostMessage(h, Constants.WM_KEYUP_MSG_ID, k, 0);
        }
    }
}
