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
        // Only the repository's explicit completion markers make an entry complete.
        // The legacy current argument remains for snapshot/test source compatibility.
        public GlitterGalleryEntry(int index,GlitterLevel level,int current,bool marked)
        {Index=index;Level=level;Completed=marked;Status=Completed?"pending":"unfinished";}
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
        bool buttonConnected;
        void ConnectButton(){if(buttonConnected||!button)return;button.onClick.AddListener(Activate);buttonConnected=true;}
        void DisconnectButton(){if(!buttonConnected)return;if(button)button.onClick.RemoveListener(Activate);buttonConnected=false;}
        void Awake()=>ConnectButton();
        void OnEnable(){if(Entry!=null)ConnectButton();}
        void OnDisable()=>Unbind();
        void OnDestroy()=>DisconnectButton();
        public void Show(GlitterGalleryEntry entry,Material grayMaterial)
        {
            if(entry==null)throw new System.ArgumentNullException(nameof(entry));
            ConnectButton();
            Entry=entry;index=entry.Index;button.interactable=entry.Completed;caption.text="Level."+(index+1);
            artwork.material=entry.Completed?null:grayMaterial;SetPreview(null,entry.Status);
        }
        public void Unbind()
        {
            DisconnectButton();Entry=null;index=-1;
            if(button)button.interactable=false;
            if(artwork){artwork.texture=null;artwork.enabled=false;artwork.material=null;}
            if(caption)caption.text="";
        }
        public void SetPreview(Texture2D texture,string status)
        {
            if(Entry==null)return;SetPreview(Entry.Index,texture,status);
        }
        public bool SetPreview(int expectedIndex,Texture2D texture,string status)
        {
            if(Entry==null||Entry.Index!=expectedIndex)return false;
            Entry.Status=status;artwork.texture=texture;artwork.enabled=texture!=null;
            if(texture==null)return true;
            var box=artworkClip.rect.size;float scale=Mathf.Min(box.x/texture.width,box.y/texture.height);
            artwork.rectTransform.sizeDelta=new Vector2(texture.width,texture.height)*scale;
            return true;
        }
        public void Activate(){if(Entry!=null&&Entry.Completed&&button&&button.interactable)Activated?.Invoke(index);}
    }
}
