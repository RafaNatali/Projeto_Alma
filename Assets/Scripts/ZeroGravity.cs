using UnityEngine;

// Diz se o mapa atual é de gravidade zero. Só a arena que não tem gravidade liga isto.
// Com ele desligado, nada do que é próprio da gravidade zero acontece.
public static class ZeroGravity
{
    public static bool Active { get; private set; }
    // Área de combate: uma bola achatada. Fora dela o mecha é trazido de volta aos poucos.
    public static Vector3 Center { get; private set; }
    public static Vector3 Size { get; private set; } = Vector3.one; // do centro até a borda em cada eixo (m)

    public static void Enter(Vector3 center, Vector3 size)
    {
        Active = true;
        Center = center;
        Size = size;
    }

    public static void Leave() => Active = false;

    // 0 = no centro, 1 = na borda, mais que 1 = fora.
    public static float EdgeOf(Vector3 point)
    {
        Vector3 local = point - Center;
        return new Vector3(local.x / Size.x, local.y / Size.y, local.z / Size.z).magnitude;
    }

    // Traz um ponto para dentro da área.
    public static Vector3 Clamp(Vector3 point, float edge = 1f)
    {
        float now = EdgeOf(point);
        return now <= edge ? point : Center + (point - Center) * (edge / now);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Active = false;
}
