using System;
using System.Collections;
using UnityEngine;

internal static class FotoPerfilPath
{
    internal static IEnumerator Elegir(Action<string,string> listo)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var actividad = player.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var perfil = new AndroidJavaClass("co.umng.campus.FotoCampus"))
        {
            perfil.CallStatic("elegir", actividad);
            float limite = Time.realtimeSinceStartup+180;
            while (true)
            {
                yield return new WaitForSecondsRealtime(.25f);
                string valor = perfil.CallStatic<string>("leer");
                if (string.IsNullOrEmpty(valor) && Time.realtimeSinceStartup<limite) continue;
                if (string.IsNullOrEmpty(valor) || valor=="cancelar") listo(null,null);
                else if (valor=="error") listo(null,"No se pudo leer esa foto.");
                else listo(valor,null);
                break;
            }
        }
#elif UNITY_EDITOR
        string archivo = UnityEditor.EditorUtility.OpenFilePanel("Foto de perfil","","jpg,jpeg,png");
        if (archivo.Length>0)
        {
            var t = new Texture2D(2,2);
            var recorte = new Texture2D(256,256,TextureFormat.RGB24,false);
            try
            {
                if (new System.IO.FileInfo(archivo).Length>12000000 || !t.LoadImage(System.IO.File.ReadAllBytes(archivo)))
                    throw new FormatException();
                float lado = Mathf.Min(t.width,t.height);
                for (int i=0;i<256;i++)
                for (int j=0;j<256;j++)
                    recorte.SetPixel(i,j,t.GetPixelBilinear(.5f+(i/255f-.5f)*lado/t.width,.5f+(j/255f-.5f)*lado/t.height));
                recorte.Apply();
                listo(Convert.ToBase64String(recorte.EncodeToJPG(85)),null);
            }
            catch(Exception) { listo(null,"Elige un JPG o PNG menor de 12 MB."); }
            finally { UnityEngine.Object.Destroy(t); UnityEngine.Object.Destroy(recorte); }
        }
#else
        listo(null,"La selección de foto está habilitada en Android y en el Editor.");
#endif
        yield break;
    }
}
