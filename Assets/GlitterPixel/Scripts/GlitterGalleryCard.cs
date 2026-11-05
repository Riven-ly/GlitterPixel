using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterGalleryEntry
    {
        public readonly int Index;
        public readonly GlitterLevel Level;
        public readonly bool Completed;
        public string Status;
        // The Unity save merges the original database and progress-slot completed flags.
        // A full order alone is not is_progress_marked_completed in the original.
        public GlitterGalleryEntry(int index,GlitterLevel level,int current,bool marked)
        {Index=index;Level=level;Completed=index<current||marked;Status=Completed?"pending":"unfinished";}
    }

    public sealed class GlitterGalleryCard : MonoBehaviour
    {
        public int index;
        public Button button;
        public RawImage artwork;
        public RectTransform artworkClip;
        public Text caption;
        public GlitterGalleryEntry Entry {get;private set;}
        public event System.Action<int> Activated;
        void Awake(){if(button)button.onClick.AddListener(Activate);}
        void OnDestroy(){if(button)button.onClick.RemoveListener(Activate);}
        public void Show(GlitterGalleryEntry entry,Material grayMaterial)
        {
            Entry=entry;index=entry.Index;button.interactable=entry.Completed;caption.text="Level "+(index+1);
            artwork.material=entry.Completed?null:grayMaterial;SetPreview(null,entry.Status);
        }
        public void SetPreview(Texture2D texture,string status)
        {
            Entry.Status=status;artwork.texture=texture;artwork.enabled=texture!=null;
            if(texture==null)return;
            var box=artworkClip.rect.size;float scale=Mathf.Min(box.x/texture.width,box.y/texture.height);
            artwork.rectTransform.sizeDelta=new Vector2(texture.width,texture.height)*scale;
        }
        public void Activate(){if(Entry!=null&&Entry.Completed&&button&&button.interactable)Activated?.Invoke(index);}
    }
}
