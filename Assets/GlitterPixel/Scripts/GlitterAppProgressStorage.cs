using System.IO;
using System.Linq;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        public GlitterProgressStore ProgressStore {get;private set;}
        public GlitterProgressSaveQueue ProgressSaves {get;}=new GlitterProgressSaveQueue();
        bool progressContextActive,progressSavePending;
        int progressSkinRevision;
        public bool ProgressContextActive=>progressContextActive;
        void InitializeProgressStorage()=>ProgressStore=new GlitterProgressStore(Path.GetDirectoryName(Player.ProfilePath),Player,artworkCache);
        void BeginProgressContext(bool gameplay)
        {ProgressSaves.Begin();progressContextActive=gameplay;progressSavePending=false;progressSkinRevision=0;}
        void EndProgressContext()
        {progressSavePending=false;ProgressSaves.CancelWaitingAndWait();progressContextActive=false;}
        GlitterProgressPayload ProgressPayload()
        {
            var order=State.Order.ToArray();return new GlitterProgressPayload{Directory=ProgressStore.DirectoryFor(Levels[LevelIndex].level_id),LevelId=Levels[LevelIndex].level_id,Width=State.Board.Width,Height=State.Board.Height,Order=order,Bits=GlitterProgressSlots.BitsFromOrder(State.Board.Width,State.Board.Height,order),Completed=State.Complete,SkinRevision=progressSkinRevision};
        }
        void MirrorProgress()
        {levelSave.order=State.Order.ToArray();levelSave.skin=Player.skin;}
        void QueueProgressSave()
        {
            if(!progressContextActive||State==null)return;MirrorProgress();progressSavePending=true;Player.Save();
        }
        void ProgressSkinChanged(){progressSkinRevision++;QueueProgressSave();}
        void TickProgressStorage()
        {
            ProgressSaves.Tick();if(!progressSavePending||!progressContextActive||State==null)return;progressSavePending=false;ProgressSaves.Enqueue(ProgressPayload());
        }
        public bool SaveProgressNow(bool force=false)
        {
            if(!progressContextActive||Player==null||State==null||levelSave==null)return false;
            MirrorProgress();Player.Save();progressSavePending=false;return ProgressSaves.SaveNow(ProgressPayload(),force);
        }
    }
}
