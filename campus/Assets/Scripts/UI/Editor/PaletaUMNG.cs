using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Convierte a la paleta UMNG los verdes que la escena abierta trae guardados en sus Image, RawImage, Text y
/// TMP_Text (todo lo que hereda de Graphic, también los objetos desactivados).
/// Menú: Campus > Aplicar paleta UMNG a la escena abierta. Después guarda la escena (Ctrl+S).
///
/// Regla por tono (los grises, blancos, negros, rojos y azules no se tocan; la opacidad se conserva):
///  · verde intenso y claro u oscuro medio (marca, botones, títulos)  → Azul
///  · verde intenso muy oscuro (texto sobre fondo claro)               → Oscuro
///  · verde grisáceo oscuro (texto principal #3d5245 y parecidos)      → Oscuro
///  · verde grisáceo casi blanco (menta de fondos)                     → FondoCampo
///  · verde grisáceo medio (menta de botones y etiquetas)              → AzulClaro
/// Se puede repetir sin problema: lo que ya es azul no se vuelve a cambiar. Ctrl+Z lo deshace.
/// </summary>
public static class PaletaUMNG
{
    [MenuItem("Campus/Aplicar paleta UMNG a la escena abierta")]
    public static void Aplicar()
    {
        Graphic[] graficos = Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int cambios = 0;
        foreach (Graphic g in graficos)
        {
            if (g == null || EditorUtility.IsPersistent(g)) continue;   // solo objetos de la escena, no assets
            if (!PaletaEscena.Convertir(g.color, out Color nuevo)) continue;

            Undo.RecordObject(g, "Paleta UMNG");
            g.color = nuevo;
            EditorUtility.SetDirty(g);
            if (PrefabUtility.IsPartOfPrefabInstance(g)) PrefabUtility.RecordPrefabInstancePropertyModifications(g);
            cambios++;
        }

        if (cambios > 0) EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[Paleta UMNG] {cambios} color(es) verde(s) cambiado(s) de {graficos.Length} elementos de interfaz. " +
                  (cambios > 0 ? "Guarda la escena (Ctrl+S)." : "No había verdes: la escena ya está en la paleta UMNG."));
    }
}
