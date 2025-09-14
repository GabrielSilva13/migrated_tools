// Utils/AppState.cs (novo arquivo)
namespace _4RTools.Utils
{
    public static class AppState
    {
        // Volatile para visibilidade entre threads
        public static volatile bool IsOn = false;
        // Opcional: tecla de toggle, para não bloquear ela
        public static System.Windows.Forms.Keys ToggleKey = System.Windows.Forms.Keys.None;
    }
}
