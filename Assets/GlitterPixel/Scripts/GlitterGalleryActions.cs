using System;
using System.IO;
using System.Threading.Tasks;

namespace GlitterPixel
{
    /// <summary>Exports a completed image snapshot; it never reads global player paths or UI instances.</summary>
    public static class GlitterGalleryActions
    {
        static GlitterArtworkExportResult SnapshotExport(string source,string directory)
        {
            try
            {
                if(!File.Exists(source))return new GlitterArtworkExportResult{Error="Completed artwork is unavailable."};
                var bytes=File.ReadAllBytes(source);GlitterGalleryPng.Decode(bytes,1024);
                string folder=Path.Combine(directory,"Artwork","Exports");Directory.CreateDirectory(folder);
                string path=Path.Combine(folder,Guid.NewGuid().ToString("N")+".png");File.WriteAllBytes(path,bytes);
                return new GlitterArtworkExportResult{Success=true,Path=path};
            }
            catch(IOException e){return new GlitterArtworkExportResult{Error=e.Message};}
            catch(InvalidDataException e){return new GlitterArtworkExportResult{Error=e.Message};}
            catch(UnauthorizedAccessException e){return new GlitterArtworkExportResult{Error=e.Message};}
        }
        public static async Task<GlitterArtworkExportResult> ExportAsync(string source,string id,bool saving,string profileDirectory)
        {
            if(string.IsNullOrEmpty(profileDirectory))throw new ArgumentException("An explicit profile directory is required.",nameof(profileDirectory));
            var snapshot=await Task.Run(()=>SnapshotExport(source,profileDirectory));if(!snapshot.Success)return snapshot;
            try
            {
                string name=saving?"glitter_pixel_"+id+"_"+DateTimeOffset.UtcNow.ToUnixTimeSeconds()+".png":"glitter_pixel_"+id+".png";
                return saving?await GlitterPlatformArtwork.Save(snapshot.Path,name,profileDirectory):await GlitterPlatformArtwork.Share(snapshot.Path,name);
            }
            finally{File.Delete(snapshot.Path);}
        }
    }
}
