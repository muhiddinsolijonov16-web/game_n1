package com.uznovagames.ordenix;

import android.app.Activity;
import android.os.CancellationSignal;
import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;
import androidx.credentials.exceptions.NoCredentialException;
import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;

/** Google hisobini tanlash oynasini ochadi. C# natijani status orqali kutadi. */
public final class GoogleSignInBridge {
    public static final int PENDING = 0, DONE = 1, CANCELLED = 2, FAILED = 3;

    private static volatile int status = PENDING;
    private static volatile String result = "";

    public static int status() { return status; }

    /** DONE bo'lsa ID token, FAILED bo'lsa xato matni. */
    public static String result() { return result; }

    public static void signIn(final Activity activity, final String webClientId, final String nonce) {
        status = PENDING;
        result = "";
        activity.runOnUiThread(() -> {
            try {
                GetSignInWithGoogleOption option =
                        new GetSignInWithGoogleOption.Builder(webClientId).setNonce(nonce).build();
                GetCredentialRequest request =
                        new GetCredentialRequest.Builder().addCredentialOption(option).build();
                CredentialManager.create(activity).getCredentialAsync(activity, request,
                        new CancellationSignal(), Runnable::run,
                        new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                            @Override
                            public void onResult(GetCredentialResponse response) {
                                finish(response.getCredential());
                            }

                            @Override
                            public void onError(GetCredentialException error) {
                                if (error instanceof GetCredentialCancellationException) {
                                    set(CANCELLED, "");
                                } else if (error instanceof NoCredentialException) {
                                    set(FAILED, "Telefonda Google hisobi topilmadi");
                                } else {
                                    set(FAILED, error.getType() + ": " + error.getMessage());
                                }
                            }
                        });
            } catch (Exception e) {
                set(FAILED, e.toString());
            }
        });
    }

    private static void finish(Credential credential) {
        try {
            if (credential instanceof CustomCredential && GoogleIdTokenCredential
                    .TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(credential.getType())) {
                CustomCredential custom = (CustomCredential) credential;
                set(DONE, GoogleIdTokenCredential.createFrom(custom.getData()).getIdToken());
            } else {
                set(FAILED, "Kutilmagan javob turi");
            }
        } catch (Exception e) {
            set(FAILED, e.toString());
        }
    }

    // natija status'dan oldin yoziladi
    private static void set(int newStatus, String text) {
        result = text;
        status = newStatus;
    }
}
