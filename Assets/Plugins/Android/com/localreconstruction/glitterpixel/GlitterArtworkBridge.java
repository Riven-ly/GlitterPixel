package com.localreconstruction.glitterpixel;

import android.app.Activity;
import android.content.ClipData;
import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Intent;
import android.media.MediaScannerConnection;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.provider.MediaStore;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.OutputStream;

public final class GlitterArtworkBridge {
    public interface ResultCallback { void completed(boolean success, String message); }
    private static void copy(File source, OutputStream destination) throws IOException {
        try (FileInputStream input = new FileInputStream(source)) {
            byte[] buffer = new byte[8192]; int size;
            while ((size = input.read(buffer)) != -1) destination.write(buffer, 0, size);
            destination.flush();
        }
    }
    public static String save(Activity activity, String source, String displayName) throws IOException {
        if (Build.VERSION.SDK_INT >= 29) {
            ContentResolver resolver = activity.getContentResolver(); ContentValues values = new ContentValues();
            values.put(MediaStore.Images.Media.DISPLAY_NAME, displayName); values.put(MediaStore.Images.Media.MIME_TYPE, "image/png");
            values.put(MediaStore.Images.Media.RELATIVE_PATH, Environment.DIRECTORY_DCIM + "/GlitterPixel"); values.put(MediaStore.Images.Media.IS_PENDING, 1);
            Uri uri = resolver.insert(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, values);
            if (uri == null) throw new IOException("MediaStore did not create an image.");
            try {
                try (OutputStream output = resolver.openOutputStream(uri)) { if (output == null) throw new IOException("MediaStore did not open the image."); copy(new File(source), output); }
                values.clear(); values.put(MediaStore.Images.Media.IS_PENDING, 0); if (resolver.update(uri, values, null, null) <= 0) throw new IOException("MediaStore did not publish the image."); return uri.toString();
            } catch (IOException | RuntimeException error) { resolver.delete(uri, null, null); throw error; }
        }
        File directory = new File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DCIM), "GlitterPixel");
        if (!directory.isDirectory() && !directory.mkdirs()) throw new IOException("DCIM directory could not be created.");
        File target = new File(directory, displayName); try (FileOutputStream output = new FileOutputStream(target)) { copy(new File(source), output); }
        MediaScannerConnection.scanFile(activity, new String[]{target.getAbsolutePath()}, new String[]{"image/png"}, null); return target.getAbsolutePath();
    }
    public static void share(Activity activity, String source, String displayName, String title, ResultCallback callback) {
        try {
            File directory = new File(activity.getCacheDir(), "artwork-share"); if (!directory.isDirectory() && !directory.mkdirs()) throw new IOException("Share directory could not be created.");
            File target = new File(directory, displayName); try (FileOutputStream output = new FileOutputStream(target)) { copy(new File(source), output); }
            Uri uri = new Uri.Builder().scheme("content").authority(activity.getPackageName() + ".artwork").appendPath(displayName).build();
            Intent send = new Intent(Intent.ACTION_SEND).setType("image/png").putExtra(Intent.EXTRA_STREAM, uri).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            send.setClipData(ClipData.newUri(activity.getContentResolver(), displayName, uri));
            activity.runOnUiThread(() -> { try { activity.startActivity(Intent.createChooser(send, title)); callback.completed(true, ""); } catch (RuntimeException error) { callback.completed(false, error.toString()); } });
        } catch (IOException | RuntimeException error) { callback.completed(false, error.toString()); }
    }
}
