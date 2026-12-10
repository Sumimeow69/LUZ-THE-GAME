using UnityEngine;
using UnityEngine.InputSystem;

// Botones por posicion: funciona con los nombres de Xbox y PlayStation.
public static class ControlesJuego
{
    private static int frameInteraccion = -1;
    private static int frameVolver = -1;
    private static Gamepad mandoTeleport;
    private static bool stickIzquierdoListo = true;
    private static bool stickDerechoListo = true;
    private static int frameSticks = -1;
    private static int direccionSticks = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        frameInteraccion = frameVolver = frameSticks = -1;
        mandoTeleport = null;
        stickIzquierdoListo = stickDerechoListo = true;
        direccionSticks = -1;
    }

    public static Vector2 Movimiento
    {
        get
        {
            Vector2 teclado = Vector2.zero;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.aKey.isPressed) teclado.x = -1f;
                if (k.dKey.isPressed) teclado.x = 1f;
                if (k.sKey.isPressed) teclado.y = -1f;
                if (k.wKey.isPressed) teclado.y = 1f;
            }
            Vector2 stick = Gamepad.current != null ? Gamepad.current.leftStick.ReadValue() : Vector2.zero;
            return teclado != Vector2.zero ? teclado : Vector2.ClampMagnitude(stick, 1f);
        }
    }

    public static bool InteraccionPulsada => frameInteraccion != Time.frameCount &&
        ((Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
         (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame));

    public static bool VolverPulsado => frameVolver != Time.frameCount &&
        Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;

    public static bool PausaPulsada =>
        (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

    public static void ConsumirInteraccion() => frameInteraccion = Time.frameCount;
    public static void ConsumirVolver() => frameVolver = Time.frameCount;

    public static int DireccionTeleport()
    {
        // Leerlos tambien fuera de los cuadros evita que el stick usado para
        // caminar dispare un TP al entrar sin haberlo soltado.
        int stick = DireccionSticksTeleport();
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.wasPressedThisFrame) return 0;
            if (k.aKey.wasPressedThisFrame) return 1;
            if (k.sKey.wasPressedThisFrame) return 2;
            if (k.dKey.wasPressedThisFrame) return 3;
        }
        var mando = Gamepad.current;
        if (mando == null) return -1;
        if (mando.dpad.up.wasPressedThisFrame) return 0;
        if (mando.dpad.left.wasPressedThisFrame) return 1;
        if (mando.dpad.down.wasPressedThisFrame) return 2;
        if (mando.dpad.right.wasPressedThisFrame) return 3;
        return stick;
    }

    private static int DireccionSticksTeleport()
    {
        var mando = Gamepad.current;
        if (mandoTeleport != mando)
        {
            mandoTeleport = mando;
            stickIzquierdoListo = stickDerechoListo = true;
            frameSticks = -1;
        }
        if (frameSticks == Time.frameCount) return direccionSticks;
        frameSticks = Time.frameCount;
        direccionSticks = -1;
        if (mando == null) return -1;
        int izquierda = LeerStickTeleport(mando.leftStick.ReadValue(), ref stickIzquierdoListo);
        int derecha = LeerStickTeleport(mando.rightStick.ReadValue(), ref stickDerechoListo);
        direccionSticks = izquierda >= 0 ? izquierda : derecha;
        return direccionSticks;
    }

    private static int LeerStickTeleport(Vector2 valor, ref bool listo)
    {
        float intensidad = Mathf.Max(Mathf.Abs(valor.x), Mathf.Abs(valor.y));
        if (intensidad <= 0.25f) { listo = true; return -1; }
        if (!listo || intensidad < 0.6f) return -1;
        listo = false;
        // En diagonal elegir un solo enlace, segun el eje predominante.
        if (Mathf.Abs(valor.y) >= Mathf.Abs(valor.x)) return valor.y > 0f ? 0 : 2;
        return valor.x < 0f ? 1 : 3;
    }

    public static bool PaginaDerecha =>
        (Keyboard.current != null && (Keyboard.current.dKey.wasPressedThisFrame || Keyboard.current.rightArrowKey.wasPressedThisFrame)) ||
        (Gamepad.current != null && (Gamepad.current.dpad.right.wasPressedThisFrame || Gamepad.current.rightShoulder.wasPressedThisFrame));

    public static bool PaginaIzquierda =>
        (Keyboard.current != null && (Keyboard.current.aKey.wasPressedThisFrame || Keyboard.current.leftArrowKey.wasPressedThisFrame)) ||
        (Gamepad.current != null && (Gamepad.current.dpad.left.wasPressedThisFrame || Gamepad.current.leftShoulder.wasPressedThisFrame));
}
