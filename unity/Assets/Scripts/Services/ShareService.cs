using System;
using UnityEngine;

namespace TarlaKafe.Services
{
    /// <summary>Saves a picture to the gallery and opens Android's share sheet (Android 10+, no permission needed).</summary>
    public static class ShareService
    {
        public static bool Share(byte[] png, string message)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    if (version.GetStatic<int>("SDK_INT") < 29) return false;

                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (var values = new AndroidJavaObject("android.content.ContentValues"))
                using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
                {
                    values.Call("put", "_display_name", "berryacre_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                    values.Call("put", "mime_type", "image/png");
                    values.Call("put", "relative_path", "Pictures/BerryAcre");
                    var collection = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                    var item = resolver.Call<AndroidJavaObject>("insert", collection, values);
                    if (item == null) return false;

                    using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", item))
                    {
                        var bytes = new sbyte[png.Length];
                        Buffer.BlockCopy(png, 0, bytes, 0, png.Length);
                        stream.Call("write", bytes);
                        stream.Call("close");
                    }

                    using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                    using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                    {
                        intent.Call<AndroidJavaObject>("setType", "image/png");
                        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", item);
                        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", message);
                        intent.Call<AndroidJavaObject>("addFlags", 1); // FLAG_GRANT_READ_URI_PERMISSION
                        activity.Call("startActivity", intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, message));
                    }
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Share failed: " + e.Message);
                return false;
            }
#else
            return false;
#endif
        }
    }
}
