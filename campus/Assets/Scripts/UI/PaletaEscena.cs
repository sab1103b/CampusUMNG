using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Convierte a la paleta UMNG los verdes que la escena trae guardados en sus Image, RawImage, Text y TMP_Text
/// (todo lo que hereda de Graphic, también los objetos desactivados). Se aplica sola al iniciar la interfaz, así la
/// app nunca muestra verde aunque la escena no se haya convertido; el menú del Editor (PaletaUMNG) guarda el cambio.
///
/// Regla por tono (grises, blancos, negros, rojos y azules no se tocan; la opacidad se conserva):
///  · verde intenso, claro u oscuro medio (marca, botones, títulos) → Azul
///  · verde intenso muy oscuro, o grisáceo oscuro (texto)           → Oscuro
///  · verde grisáceo casi blanco (menta de fondos)                  → FondoCampo
///  · verde grisáceo medio (menta de botones y etiquetas)           → AzulClaro
/// </summary>
public static class PaletaEscena
{
    private const float TonoMin = 70f, TonoMax = 175f;   // del verde amarillento al verde azulado (grados)

    /// <summary>Cambia los verdes de todos los Graphic de la escena; devuelve cuántos cambió.</summary>
    public static int Aplicar()
    {
        int cambios = 0;
        foreach (Graphic g in Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (g == null || !Convertir(g.color, out Color nuevo)) continue;
            g.color = nuevo;
            cambios++;
        }
        return cambios;
    }

    /// <summary>Devuelve el color de la paleta que reemplaza a un verde; false si el color no es verde.</summary>
    public static bool Convertir(Color c, out Color nuevo)
    {
        nuevo = c;
        Color.RGBToHSV(c, out float h, out float s, out float v);
        float tono = h * 360f;
        if (s < 0.05f || v < 0.05f || tono < TonoMin || tono > TonoMax) return false;   // gris, blanco, negro u otro tono

        Color destino;
        if (s >= 0.35f) destino = v < 0.30f ? UIRapida.Oscuro : UIRapida.Azul;
        else if (v < 0.5f) destino = UIRapida.Oscuro;
        else if (v >= 0.85f) destino = UIRapida.FondoCampo;
        else destino = UIRapida.AzulClaro;

        destino.a = c.a;
        nuevo = destino;
        return true;
    }
}
