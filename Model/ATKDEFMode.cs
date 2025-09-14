using System;
using Newtonsoft.Json;
using _4RTools.Utils;
using System.Threading;
using System.Drawing;
using System.Windows.Input;
using System.Collections.Generic;
using System.Windows.Forms;

namespace _4RTools.Model
{
    public enum ATKDEFEnum
    {
        ATK = 0,
        DEF = 1,
    }

    public class ATKDEFMode : Action
    {
        public static string ACTION_NAME_ATKDEF = "ATKDEFMode";
        private _4RThread thread;

        public int ahkDelay { get; set; } = 10;
        public int switchDelay { get; set; } = 50;
        public Keys keySpammer { get; set; }
        public bool keySpammerWithClick { get; set; } = true;
        public Dictionary<string, Key> defKeys { get; set; } = new Dictionary<string, Key>();
        public Dictionary<string, Key> atkKeys { get; set; } = new Dictionary<string, Key>();

        public string GetActionName() => ACTION_NAME_ATKDEF;

        public string GetConfiguration() => JsonConvert.SerializeObject(this);

        public void Start()
        {
            // garante que não ficam duas threads
            Stop();

            // se o app estiver OFF, nem inicia
            if (!AppState.IsOn) return;

            Client roClient = ClientSingleton.GetClient();
            if (roClient != null)
            {
                this.thread = new _4RThread(_ => AHKThreadExecution(roClient));
                _4RThread.Start(this.thread);
            }
        }

        private int AHKThreadExecution(Client roClient)
        {
            try
            {
                // se desligou, só yielda e volta
                if (!AppState.IsOn)
                {
                    Thread.Sleep(20);
                    return 0;
                }

                // precisa ter tecla configurada e estar pressionada
                if (this.keySpammer == Key.None || !Keyboard.IsKeyDown(this.keySpammer))
                {
                    Thread.Sleep(5);
                    return 0;
                }

                Keys spamKeyWinForms = toKeys(keySpammer);

                // 1) equipa ATK
                foreach (Key k in atkKeys.Values)
                {
                    if (!AppState.IsOn) break;
                    Interop.PostMessage(roClient.process.MainWindowHandle, Constants.WM_KEYDOWN_MSG_ID, toKeys(k), 0);
                    Thread.Sleep(this.switchDelay);
                }

                // 2) spamma enquanto a tecla estiver pressionada E app ON
                if (this.keySpammerWithClick)
                {
                    while (AppState.IsOn && Keyboard.IsKeyDown(keySpammer))
                    {
                        Interop.PostMessage(roClient.process.MainWindowHandle, Constants.WM_KEYDOWN_MSG_ID, spamKeyWinForms, 0);
                        Interop.PostMessage(roClient.process.MainWindowHandle, Constants.WM_LBUTTONDOWN, 0, 0);
                        Thread.Sleep(1);
                        Interop.PostMessage(roClient.process.MainWindowHandle, Constants.WM_LBUTTONUP, 0, 0);
                        Thread.Sleep(this.ahkDelay);
                    }
                }
                else
                {
                    while (AppState.IsOn && Keyboard.IsKeyDown(keySpammer))
                    {
                        Interop.PostMessage(roClient.process.MainWindowHandle, Constants.WM_KEYDOWN_MSG_ID, spamKeyWinForms, 0);
                        Thread.Sleep(this.ahkDelay);
                    }
                }

                // 3) equipa DEF
                foreach (Key k in defKeys.Values)
                {
                    if (!AppState.IsOn) break;
                    Interop.PostMessage(roClient.process.MainWindowHandle, Constants.WM_KEYDOWN_MSG_ID, toKeys(k), 0);
                    Thread.Sleep(this.switchDelay);
                }

                return 0;
            }
            catch
            {
                // evita matar a thread por exceção esporádica (janela fechou, etc.)
                Thread.Sleep(25);
                return 0;
            }
        }

        public void AddSwitchItem(string dictKey, Key k, ATKDEFEnum type)
        {
            Dictionary<string, Key> map = (type == ATKDEFEnum.DEF) ? this.defKeys : this.atkKeys;

            if (map.ContainsKey(dictKey))
                RemoveSwitchEntry(dictKey, type);

            if (k != Key.None)
                map.Add(dictKey, k);
        }

        public void RemoveSwitchEntry(string dictKey, ATKDEFEnum type)
        {
            Dictionary<string, Key> map = (type == ATKDEFEnum.DEF) ? this.defKeys : this.atkKeys;
            map.Remove(dictKey);
        }

        private Keys toKeys(Key k) => (Keys)Enum.Parse(typeof(Keys), k.ToString());

        public void Stop()
        {
            _4RThread.Stop(this.thread);
            this.thread = null;
        }
    }
}
