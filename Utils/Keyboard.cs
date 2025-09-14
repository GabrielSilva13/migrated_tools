using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace _4RTools.Utils
{
    public static class Keyboard
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        public static bool IsKeyDown(Keys key)
        {
            // bit 15 indica estado "down"
            return (GetAsyncKeyState((int)key) & 0x8000) != 0;
        }
    }
}
