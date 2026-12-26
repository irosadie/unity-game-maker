using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace Example.Feedback.EditorTools
{
#if UNITY_ANDROID
    /// <summary>Adds the VIBRATE permission to the unityLibrary manifest; the Gradle merger passes it on to the APK/AAB.</summary>
    sealed class AndroidVibratePermission : IPostGenerateGradleAndroidProject
    {
        const string Ns = "http://schemas.android.com/apk/res/android", Permission = "android.permission.VIBRATE";
        public int callbackOrder => 50;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string path = Path.Combine(unityLibraryPath, "src/main/AndroidManifest.xml");
            var doc = new XmlDocument { PreserveWhitespace = true }; doc.Load(path);
            var root = doc.DocumentElement;
            foreach (XmlNode n in root.GetElementsByTagName("uses-permission"))
                if (n is XmlElement e && e.GetAttribute("name", Ns) == Permission) return;
            var node = doc.CreateElement("uses-permission");
            node.SetAttribute("name", Ns, Permission);
            root.AppendChild(node); doc.Save(path);
            Debug.Log("EXAMPLE VIBRATE permission added to " + path);
        }
    }
#endif

#if UNITY_IOS
    /// <summary>Links CoreHaptics into the Xcode project.</summary>
    sealed class IosHapticFramework : IPostprocessBuildWithReport
    {
        public int callbackOrder => 50;
        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS) return;
            string path = PBXProject.GetPBXProjectPath(report.summary.outputPath);
            var project = new PBXProject(); project.ReadFromFile(path);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "CoreHaptics.framework", false);
            project.WriteToFile(path);
        }
    }
#endif
}
