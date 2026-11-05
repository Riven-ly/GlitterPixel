using System;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        public GlitterLaunchEntries LaunchEntries {get;private set;}
        void InitializeLaunchEntries()
        {
            LaunchEntries=new GlitterLaunchEntries(Player,Player.Save);bool userArgs=false;
            foreach(string argument in Environment.GetCommandLineArgs())
            {if(argument=="--"){userArgs=true;continue;}if(userArgs&&argument.StartsWith("--skin-entry=",StringComparison.Ordinal))ApplyLaunchEntry(argument.Substring("--skin-entry=".Length));}
        }
        public bool ApplyLaunchEntry(string entry)
        {
            string before=Player.skin+"|"+LaunchEntries.CurrentVariant;if(!LaunchEntries.Apply(entry))return false;
            if(State==null||LaunchEntries.PendingEntryId.Length>0||before==Player.skin+"|"+LaunchEntries.CurrentVariant)return true;
            if(homePage.activeSelf)ShowHomeCore(false);
            else if(galleryPage.activeSelf){galleryPage.SetActive(false);galleryPage.SetActive(true);galleryView.Show();}
            return true;
        }
    }
}
