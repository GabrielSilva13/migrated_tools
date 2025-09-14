using System;
using System.Threading;
using System.Windows.Input;
using System.Windows.Forms;
using System.Collections.Generic;
using Newtonsoft.Json;
using _4RTools.Utils;

namespace _4RTools.Model
{
    public class AutoBuff : Action
    {
        public static string ACTION_NAME_AUTOBUFF = "Autobuff";

        private _4RThread thread;
        public int delay { get; set; } = 300; // intervalo principal entre varreduras
        public Dictionary<EffectStatusIDs, Key> buffMapping = new Dictionary<EffectStatusIDs, Key>();

        public void Start()
        {
            Stop();

            if (!AppState.IsOn) return;

            Client roClient = ClientSingleton.GetClient();
            if (roClient != null)
            {
                this.thread = AutoBuffThread(roClient);
                _4RThread.Start(this.thread);
            }
        }

        public _4RThread AutoBuffThread(Client c)
        {
            return new _4RThread(_ =>
            {
                try
                {
                    // Se o app foi desligado, só espera um pouquinho e sai deste tick
                    if (!AppState.IsOn)
                    {
                        Thread.Sleep(25);
                        return 0;
                    }

                    // Processo fechado ou cliente nulo?
                    if (c?.process == null || c.process.HasExited)
                    {
                        Thread.Sleep(250);
                        return 0;
                    }

                    if (buffMapping.Count == 0)
                    {
                        Thread.Sleep(Math.Max(10, this.delay));
                        return 0;
                    }

                    bool foundQuag = false;
                    // clona para decidir o que ainda precisa aplicar neste tick
                    var bmClone = new Dictionary<EffectStatusIDs, Key>(this.buffMapping);

                    for (int i = 0; i < Constants.MAX_BUFF_LIST_INDEX_SIZE; i++)
                    {
                        uint currentStatus = c.CurrentBuffStatusCode(i);
                        EffectStatusIDs status = (EffectStatusIDs)currentStatus;

                        if (status == EffectStatusIDs.IGNORE || status == EffectStatusIDs.IGNORE_2) continue;

                        // Se OverThrust MAX está ativo, não tente aplicar OverThrust normal
                        if (status == EffectStatusIDs.OVERTHRUSTMAX && bmClone.ContainsKey(EffectStatusIDs.OVERTHRUST))
                        {
                            bmClone.Remove(EffectStatusIDs.OVERTHRUST);
                        }

                        // Se já está ativo, remove do que falta aplicar
                        if (bmClone.ContainsKey(status))
                        {
                            bmClone.Remove(status);
                        }

                        if (status == EffectStatusIDs.QUAGMIRE) foundQuag = true;
                    }

                    foreach (var item in bmClone)
                    {
                        if (!AppState.IsOn) break;

                        // Se estiver em Quag, não tente reaplicar alguns buffs (regra original)
                        if (foundQuag &&
                            (item.Key == EffectStatusIDs.CONCENTRATION ||
                             item.Key == EffectStatusIDs.INC_AGI ||
                             item.Key == EffectStatusIDs.TRUESIGHT ||
                             item.Key == EffectStatusIDs.ADRENALINE ||
                             item.Key == EffectStatusIDs.SPEARQUICKEN))
                        {
                            continue;
                        }

                        // Só buffa se HP mínimo estiver ok
                        if (c.ReadCurrentHp() >= Constants.MINIMUM_HP_TO_RECOVER)
                        {
                            this.useAutobuff(item.Value);
                            Thread.Sleep(10); // pequeno intervalo entre buffs individuais
                        }
                    }

                    Thread.Sleep(Math.Max(10, this.delay));
                    return 0;
                }
                catch
                {
                    // Falhas intermitentes (ex.: janela mudou) não devem matar a thread
                    Thread.Sleep(50);
                    return 0;
                }
            });
        }

        public void AddKeyToBuff(EffectStatusIDs status, Key key)
        {
            if (buffMapping.ContainsKey(status)) buffMapping.Remove(status);
            if (FormUtils.IsValidKey(key)) buffMapping.Add(status, key);
        }

        public void ClearKeyMapping() => buffMapping.Clear();

        public void Stop()
        {
            _4RThread.Stop(this.thread);
            this.thread = null;
        }

        public string GetConfiguration() => JsonConvert.SerializeObject(this);

        public string GetActionName() => ACTION_NAME_AUTOBUFF;

        private void useAutobuff(Key key)
        {
            if (key == Key.None) return;
            if (Keyboard.IsKeyDown(Key.LMenu) || Keyboard.IsKeyDown(Key.RMenu)) return; // ignora se ALT pressionado

            var client = ClientSingleton.GetClient();
            if (client?.process == null || client.process.HasExited) return;

            Keys k = (Keys)Enum.Parse(typeof(Keys), key.ToString());
            IntPtr h = client.process.MainWindowHandle;

            // press completo (down + up)
            Interop.PostMessage(h, Constants.WM_KEYDOWN_MSG_ID, k, 0);
            Thread.Sleep(1);
            Interop.PostMessage(h, Constants.WM_KEYUP_MSG_ID, k, 0);
        }
    }
}
