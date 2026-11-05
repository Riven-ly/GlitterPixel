namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        GlitterArtworkCache artworkCache;
        bool loadedCompletionBitmap;
        public GlitterArtworkJob CurrentArtworkJob {get;private set;}
        public GlitterArtworkCache ArtworkCache=>artworkCache;
        void FreezeAndGenerateArtwork()
        {
            if(string.IsNullOrEmpty(levelSave.completionSkin))
            {
                var style=loadedCompletionBitmap||levelSave.completed?artworkCache.ResolveStyle(Levels[LevelIndex],levelSave):new GlitterCompletedStyle(board.Skin,board.Skin=="gem"?activeGemVariant:GlitterArtworkCache.DefaultVariant(board.Skin),false);
                levelSave.completionSkin=style.Skin;levelSave.completionVariant=style.Variant;levelSave.completionStyleInferred=style.Inferred;
            }
            var frozen=artworkCache.ResolveStyle(Levels[LevelIndex],levelSave);CurrentArtworkJob=artworkCache.Ensure(Levels[LevelIndex],State.Board,frozen.Skin);
        }
        void OnDestroy(){ProgressSaves.CancelWaitingAndWait();GalleryPreviews?.Dispose();artworkCache?.Finish();levelPreparation.Finish();}
    }
}
