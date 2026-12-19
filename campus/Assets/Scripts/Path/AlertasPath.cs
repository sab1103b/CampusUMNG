using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

internal static class AlertasPath
{
    private const string Canal = "campus_eventos";
    // GetHashCode no es estable entre procesos.
    internal static int Codigo(string id)
    {
        unchecked
        {
            uint valor = 2166136261;
            foreach (char c in id) valor = (valor ^ c) * 16777619;
            return (int)(valor & 0x3fffffff) + 1;
        }
    }

    internal static IEnumerator Permiso(Action<bool> listo)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        var p = new PermissionRequest();
        while (p.Status == PermissionStatus.RequestPending) yield return null;
        listo(p.Status == PermissionStatus.Allowed);
#else
        listo(false);
#endif
        yield break;
    }

    internal static void Cancelar(string id)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.CancelNotification(Codigo(id));
#endif
    }

    internal static void Programar(EventoPath e, string sitio)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (e.inicio-900 <= DatosPath.Ahora || AndroidNotificationCenter.UserPermissionToPost != PermissionStatus.Allowed) return;
        AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
            Canal, "Agenda UMNG", "Recordatorios de eventos del campus", Importance.Default));
        var n = new AndroidNotification(e.titulo,sitio+" · "+DatosPath.Fecha(e.inicio)+" (Bogotá)",
            DateTimeOffset.FromUnixTimeSeconds(e.inicio-900).LocalDateTime) {ShouldAutoCancel=true,IntentData=e.id};
        Cancelar(e.id);
        AndroidNotificationCenter.SendNotificationWithExplicitID(n,Canal,Codigo(e.id));
#endif
    }
}
