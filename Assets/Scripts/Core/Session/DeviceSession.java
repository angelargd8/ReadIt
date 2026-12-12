package com.readit.auth;

import android.content.Context;
import android.content.SharedPreferences;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

public final class DeviceSession {
    private static final String ALIAS = "ReadIt.Session";
    private static final String PROVIDER = "AndroidKeyStore";

    private static KeyStore keyStore() throws Exception {
        KeyStore store = KeyStore.getInstance(PROVIDER);
        store.load(null);
        return store;
    }

    public static String read(Context context) throws Exception {
        SharedPreferences prefs = context.getSharedPreferences(ALIAS, Context.MODE_PRIVATE);
        String encrypted = prefs.getString("data", null);
        if (encrypted == null) return null;

        SecretKey key = (SecretKey) keyStore().getKey(ALIAS, null);
        if (key == null) return null;
        byte[] iv = Base64.decode(prefs.getString("iv", ""), Base64.NO_WRAP);
        Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.DECRYPT_MODE, key, new GCMParameterSpec(128, iv));
        byte[] data = cipher.doFinal(Base64.decode(encrypted, Base64.NO_WRAP));
        return new String(data, StandardCharsets.UTF_8);
    }

    public static void write(Context context, String json) throws Exception {
        SharedPreferences.Editor edit = context.getSharedPreferences(ALIAS, Context.MODE_PRIVATE).edit();
        KeyStore store = keyStore();
        if (json.isEmpty()) {
            boolean cleared = edit.clear().commit();
            store.deleteEntry(ALIAS);
            if (!cleared) throw new IOException();
            return;
        }

        SecretKey key = (SecretKey) store.getKey(ALIAS, null);
        if (key == null) {
            KeyGenerator generator = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, PROVIDER);
            generator.init(new KeyGenParameterSpec.Builder(ALIAS,
                    KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT)
                    .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
                    .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
                    .build());
            key = generator.generateKey();
        }

        Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.ENCRYPT_MODE, key);
        byte[] encrypted = cipher.doFinal(json.getBytes(StandardCharsets.UTF_8));
        edit.putString("iv", Base64.encodeToString(cipher.getIV(), Base64.NO_WRAP));
        edit.putString("data", Base64.encodeToString(encrypted, Base64.NO_WRAP));
        if (!edit.commit()) throw new IOException();
    }
}
