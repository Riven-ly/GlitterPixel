#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace GlitterPixel.Editor
{
    // Native OS integration only: coin haptics, old-Android gallery writes and read-only artwork URIs.
    public sealed class GlitterCompletionCoinAndroidPermission : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder=>0;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file=Path.Combine(path,"src/main/AndroidManifest.xml");var document=new XmlDocument();document.Load(file);const string android="http://schemas.android.com/apk/res/android";
            void Permission(string name,string maximum=""){foreach(XmlElement entry in document.DocumentElement.GetElementsByTagName("uses-permission"))if(entry.GetAttribute("name",android)==name)return;var value=document.CreateElement("uses-permission");value.SetAttribute("name",android,name);if(maximum.Length>0)value.SetAttribute("maxSdkVersion",android,maximum);document.DocumentElement.AppendChild(value);}
            Permission("android.permission.VIBRATE");Permission("android.permission.WRITE_EXTERNAL_STORAGE","28");var application=(XmlElement)document.DocumentElement.SelectSingleNode("application");const string providerName="com.localreconstruction.glitterpixel.ArtworkShareProvider";bool found=false;foreach(XmlElement entry in application.GetElementsByTagName("provider"))if(entry.GetAttribute("name",android)==providerName)found=true;
            if(!found){var provider=document.CreateElement("provider");provider.SetAttribute("name",android,providerName);provider.SetAttribute("authorities",android,"${applicationId}.artwork");provider.SetAttribute("exported",android,"false");provider.SetAttribute("grantUriPermissions",android,"true");application.AppendChild(provider);}document.Save(file);
        }
    }
}
#endif
