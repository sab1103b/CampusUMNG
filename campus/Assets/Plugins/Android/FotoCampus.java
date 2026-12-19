package co.umng.campus;

import android.app.Activity;
import android.app.Fragment;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.ImageDecoder;
import android.media.ThumbnailUtils;
import android.net.Uri;
import android.os.Build;
import android.util.Base64;
import java.io.ByteArrayOutputStream;
import java.io.InputStream;

// El selector del sistema sólo concede acceso temporal a la foto elegida.
@SuppressWarnings("deprecation")
public final class FotoCampus extends Fragment {
    private static volatile String resultado = "";
    public static String leer() { return resultado; }
    public static void elegir(final Activity a) {
        resultado = "";
        a.runOnUiThread(() -> {
            try {
                FotoCampus f = new FotoCampus();
                a.getFragmentManager().beginTransaction().add(f,"fotoCampus").commitNow();
                f.startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT)
                    .addCategory(Intent.CATEGORY_OPENABLE).setType("image/*"), 1);
            } catch (Exception ex) { resultado = "error"; }
        });
    }

    @Override public void onActivityResult(int request, int code, Intent data) {
        Activity a = getActivity();
        if (a == null || request != 1 || code != Activity.RESULT_OK || data == null || data.getData() == null)
            resultado = "cancelar";
        else {
            Uri uri = data.getData();
            new Thread(() -> {
                try {
                    Bitmap b;
                    if (Build.VERSION.SDK_INT >= 28) {
                        b = ImageDecoder.decodeBitmap(ImageDecoder.createSource(a.getContentResolver(), uri),
                            (d,info,s) -> {
                                int lado = Math.max(info.getSize().getWidth(),info.getSize().getHeight());
                                d.setTargetSampleSize(Math.max(1,lado/512));
                                d.setAllocator(ImageDecoder.ALLOCATOR_SOFTWARE);
                            });
                    } else {
                        BitmapFactory.Options o = new BitmapFactory.Options();
                        o.inJustDecodeBounds = true;
                        try (InputStream is = a.getContentResolver().openInputStream(uri)) {
                            BitmapFactory.decodeStream(is,null,o);
                        }
                        o.inJustDecodeBounds = false;
                        o.inSampleSize = Math.max(1,Math.max(o.outWidth,o.outHeight)/512);
                        try (InputStream is = a.getContentResolver().openInputStream(uri)) {
                            b = BitmapFactory.decodeStream(is,null,o);
                        }
                    }
                    Bitmap thumb = ThumbnailUtils.extractThumbnail(b,256,256,ThumbnailUtils.OPTIONS_RECYCLE_INPUT);
                    ByteArrayOutputStream bytes = new ByteArrayOutputStream();
                    if (!thumb.compress(Bitmap.CompressFormat.JPEG,85,bytes)) throw new IllegalStateException();
                    thumb.recycle();
                    resultado = Base64.encodeToString(bytes.toByteArray(),Base64.NO_WRAP);
                } catch (Exception ex) { resultado = "error"; }
            }).start();
        }
        if (a != null) a.getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
    }
}
