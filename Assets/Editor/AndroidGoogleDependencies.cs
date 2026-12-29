#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

/// <summary>APK yig'ilayotganda Google bilan kirish kutubxonalarini Gradle loyihasiga qo'shadi.</summary>
public class AndroidGoogleDependencies : IPostGenerateGradleAndroidProject
{
    private const string Marker = "// ordenix-google-signin";

    public int callbackOrder => 100;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        // path = unityLibrary papkasi
        string gradle = Path.Combine(path, "build.gradle");
        if (!File.ReadAllText(gradle).Contains(Marker))
        {
            File.AppendAllText(gradle, "\n" + Marker + "\ndependencies {\n" +
                "    implementation 'androidx.credentials:credentials:1.6.0'\n" +
                "    implementation 'androidx.credentials:credentials-play-services-auth:1.6.0'\n" +
                "    implementation 'com.google.android.libraries.identity.googleid:googleid:1.1.1'\n" +
                "}\n");
        }

        string properties = Path.Combine(Directory.GetParent(path).FullName, "gradle.properties");
        if (!File.Exists(properties) || !File.ReadAllText(properties).Contains("android.useAndroidX"))
            File.AppendAllText(properties, "\nandroid.useAndroidX=true\n");
    }
}
#endif
