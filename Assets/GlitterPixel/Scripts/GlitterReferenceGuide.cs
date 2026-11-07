using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    // reference_guide.gd. Geometry is authored at its original 1080 x 1920 size.
    public sealed class GlitterReferenceGuide : MonoBehaviour
    {
        public enum Gesture { Tap, DoubleTap, Pinch, Point, Approach, Text }
        public RectTransform design,panel;
        public Text label;
        public RawImage[] hands;
        public GlitterGuidePulse pulse;
        public GlitterGuideMask focus;
        public CanvasGroup opacity;
        public RectTransform actionRows;
        public Text[] actionLabels;
        public Gesture Mode { get; private set; }
        public float Elapsed { get; private set; }
        public float Factor { get; private set; }
        public bool HandsVisible { get; private set; }=true;
        public bool ColorSelection;
        public bool AnimateHands=true;
        public float TapLoopSeconds=1.1f,PinchLoopSeconds=2.4f;
        [SerializeField] Vector2 handSize=new Vector2(172,192);
        [SerializeField] Vector2 handTip=new Vector2(44,20);
        public Vector2 PanelSize=>panel.sizeDelta;
        public bool VisualVisible=>gameObject.activeInHierarchy&&design.gameObject.activeSelf;
        Vector2 target,handOffset;
        float handArtScale=1;
        readonly TextGenerator measurement=new TextGenerator();

        public void Present(Gesture gesture,string message,Vector2 targetScreen,Vector2 centerScreen)
        {
            GlitterGameplayGuidePanel.SetVisible(gameObject,true);design.gameObject.SetActive(true);Layout();Mode=gesture;Elapsed=0;HandsVisible=true;ColorSelection=false;AnimateHands=true;
            handArtScale=1;handOffset=Vector2.zero;
            focus.gameObject.SetActive(false);actionRows.gameObject.SetActive(false);panel.gameObject.SetActive(true);panel.sizeDelta=new Vector2(900,200);
            label.gameObject.SetActive(true);SetLabelRect(new Vector2(30,27));FitText(message,30,gesture==Gesture.Pinch?60:44);
            SetGeometry(targetScreen,centerScreen);DrawHands();
        }
        public void Hide(){GlitterGameplayGuidePanel.SetVisible(gameObject,false);}
        public void SetVisualVisible(bool visible){if(visible&&!design.gameObject.activeSelf)Elapsed=0;if(visible)GlitterGameplayGuidePanel.SetVisible(gameObject,true);design.gameObject.SetActive(visible);}
        public void SetHandsVisible(bool visible){HandsVisible=visible;DrawHands();}
        public void ResumeDemo(float elapsed){Elapsed=elapsed;SetHandsVisible(true);}
        public void SetHandArt(float scale){handArtScale=scale;DrawHands();}
        public void SetHandOffset(Vector2 screenOffset){handOffset=new Vector2(screenOffset.x,-screenOffset.y)/GlitterUICoordinates.PixelsPerUnit(design);}
        public void Compact(string message,float width=600,float height=144)
        {
            panel.sizeDelta=new Vector2(width,height);SetLabelRect(new Vector2(30,28));
            Measure(Wrap(message,44,label.rectTransform.sizeDelta.x),44);GrowTextPanel();FitText(message,30,44);
        }
        public void TwoLines(string message)
        {
            panel.sizeDelta=new Vector2(1000,160);SetLabelRect(new Vector2(30,28));
            int size=44;while(size>=28){if(Measure(message,size).x<=label.rectTransform.sizeDelta.x)break;size--;}
            if(size<28)Measure(Wrap(message,28,label.rectTransform.sizeDelta.x),28);GrowTextPanel();
        }
        public void ActionRows()
        {
            Present(Gesture.Text,"",Vector2.zero,Vector2.zero);panel.sizeDelta=new Vector2(900,228);label.gameObject.SetActive(false);actionRows.gameObject.SetActive(true);
            SetActionPanelWidth(900,true);
        }
        public void SetActionPanelWidth(float width,bool force=false)
        {
            width=Mathf.Clamp(width,620,900);if(!force&&Mathf.Approximately(width,panel.sizeDelta.x))return;
            panel.sizeDelta=new Vector2(width,228);
            string[] messages={"Tap here to zoom in.","Tap here to see the full picture."};
            for(int i=0;i<actionLabels.Length;i++)
            {
                var row=actionLabels[i];float available=width-row.rectTransform.anchoredPosition.x-30;
                for(int size=44;size>=30;size--)
                {
                    string wrapped=Wrap(messages[i],size,available);row.fontSize=size;row.text=wrapped;
                    var settings=row.GetGenerationSettings(Vector2.zero);settings.scaleFactor=1;settings.horizontalOverflow=HorizontalWrapMode.Overflow;settings.verticalOverflow=VerticalWrapMode.Overflow;
                    if(measurement.GetPreferredWidth(wrapped,settings)<=available&&measurement.GetPreferredHeight(wrapped,settings)<=84)break;
                }
                row.rectTransform.sizeDelta=new Vector2(available,84);
            }
        }
        public Vector2 ToDesign(Vector2 screen)
        {GlitterUICoordinates.ScreenPointToLocalPointInRectangle(design,screen,out var local);return new Vector2(local.x-design.rect.xMin,design.rect.yMax-local.y);}
        public Vector2 ToScreen(Vector2 point)=>GlitterUICoordinates.WorldToScreenPoint(design,design.TransformPoint(new Vector3(design.rect.xMin+point.x,design.rect.yMax-point.y)));
        public void SetGeometry(Vector2 targetScreen,Vector2 centerScreen)
        {
            Layout();target=ToDesign(targetScreen);var center=ToDesign(centerScreen);var half=panel.sizeDelta*.5f;
            Vector2 low=ToDesign(new Vector2(0,Screen.height))+half+Vector2.one*20;
            Vector2 high=ToDesign(new Vector2(Screen.width,0))-half-Vector2.one*20;high=Vector2.Max(low,high);
            center=new Vector2(Mathf.Clamp(center.x,low.x,high.x),Mathf.Clamp(center.y,low.y,high.y));
            GlitterUILayout.SetRect(panel,new Rect(center-half,panel.rect.size));DrawHands();
        }
        public void HighlightScreen(Rect screenRect, bool circular = false)
        {
            // Unity Rect uses bottom-left screen coordinates; the native shader uses top-left design coordinates.
            Vector2 topLeft=ToDesign(new Vector2(screenRect.xMin,screenRect.yMax)),bottomRight=ToDesign(new Vector2(screenRect.xMax,screenRect.yMin));
            Vector2 viewTop=ToDesign(new Vector2(0,Screen.height)),viewBottom=ToDesign(new Vector2(Screen.width,0));
            GlitterUILayout.SetRect(focus.rectTransform,new Rect(viewTop,viewBottom-viewTop));
            focus.gameObject.SetActive(true);focus.SetHole(new Rect(topLeft-viewTop,bottomRight-topLeft),circular);
        }
        void Layout()
        {
            var view=((RectTransform)transform).rect.size;Factor=Mathf.Min(view.x/1080,view.y/1920);
            design.localScale=Vector3.one*Factor;
            GlitterUILayout.SetPivotPosition(design,view*.5f+Vector2.Scale(new Vector2(1080,1920),new Vector2(design.pivot.x-.5f,.5f-design.pivot.y))*Factor);
        }
        void SetLabelRect(Vector2 padding)
        {label.rectTransform.anchoredPosition=new Vector2(padding.x,-padding.y);label.rectTransform.sizeDelta=panel.sizeDelta-padding*2;}
        Vector2 Measure(string message,int size)
        {
            label.fontSize=size;label.text=message;var settings=label.GetGenerationSettings(Vector2.zero);settings.scaleFactor=1;
            settings.horizontalOverflow=HorizontalWrapMode.Overflow;settings.verticalOverflow=VerticalWrapMode.Overflow;
            return new Vector2(measurement.GetPreferredWidth(message,settings),measurement.GetPreferredHeight(message,settings));
        }
        void FitText(string message,int minimum,int maximum)
        {
            Vector2 room=label.rectTransform.sizeDelta;
            for(int size=maximum;size>=minimum;size--)
            {Vector2 needed=Measure(Wrap(message,size,room.x),size);if(needed.x<=room.x&&needed.y<=room.y)return;}
            GrowTextPanel();
        }
        void GrowTextPanel()
        {
            var size=Measure(label.text,label.fontSize);Vector2 padding=new Vector2(label.rectTransform.anchoredPosition.x,-label.rectTransform.anchoredPosition.y);
            panel.sizeDelta=new Vector2(panel.sizeDelta.x,Mathf.Max(panel.sizeDelta.y,Mathf.Ceil((size.y+padding.y*2)/4)*4));SetLabelRect(padding);
        }
        string Wrap(string message,int size,float width)
        {
            var lines=new List<string>();
            foreach(string paragraph in message.Replace("\r","").Split('\n'))
            {
                string current="";
                foreach(string word in paragraph.Split(' '))
                {
                    if(Measure(word,size).x>width)
                    {
                        if(current.Length>0)lines.Add(current);current="";
                        foreach(char character in word)
                        {if(current.Length>0&&Measure(current+character,size).x>width){lines.Add(current);current=character.ToString();}else current+=character;}
                        continue;
                    }
                    string candidate=current.Length==0?word:current+" "+word;
                    if(current.Length>0&&Measure(candidate,size).x>width){lines.Add(current);current=word;}else current=candidate;
                }
                lines.Add(current);
            }
            return string.Join("\n",lines);
        }
        void Update(){if(!VisualVisible)return;if(AnimateHands)Elapsed+=Time.unscaledDeltaTime;DrawHands();}
        void OnEnable(){Elapsed=0;}
        static float Smooth(float low,float high,float at)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(low,high,at));
        static float DoublePress(float at)
        {
            if(at<.26f)return 0;if(at<.36f)return Smooth(.26f,.36f,at);if(at<.395f)return 1;
            if(at<.47f)return 1-Smooth(.395f,.47f,at);if(at<.56f)return Smooth(.47f,.56f,at);
            if(at<.595f)return 1;if(at<.7f)return 1-Smooth(.595f,.7f,at);return 0;
        }
        static float ColorLift(float at)
        {if(at<.26f)return 1-Smooth(0,.26f,at);if(at<.32f)return 0;if(at<.52f)return Smooth(.32f,.52f,at);return 1;}
        void DrawHands()
        {
            if(!HandsVisible||Mode==Gesture.Text)
            {foreach(var hand in hands)hand.gameObject.SetActive(false);pulse.gameObject.SetActive(false);return;}
            hands[0].gameObject.SetActive(true);hands[1].gameObject.SetActive(false);
            if(Mode==Gesture.Pinch)
            {
                pulse.gameObject.SetActive(false);float t=(Elapsed%PinchLoopSeconds)/PinchLoopSeconds,outFraction=.84f/.89f,phase;
                if(t<outFraction)phase=1-Mathf.Pow(1-t/outFraction,2);
                else{float u=Mathf.Clamp01((t-outFraction)/(1-outFraction));phase=1-u*u*u*(u*(u*6-15)+10);}
                float separation=Mathf.Lerp(10,180,phase);hands[1].gameObject.SetActive(true);
                PlaceHand(0,target+new Vector2(separation,0),false,.85f);PlaceHand(1,target-new Vector2(separation,0),true,.85f);return;
            }
            if(Mode==Gesture.Point)
            {pulse.gameObject.SetActive(false);PlaceHand(0,target+new Vector2(0,3*Mathf.Sin(Elapsed*Mathf.PI*2)),false,1);return;}
            bool twice=Mode==Gesture.DoubleTap;float cycle=twice?1.65f:Mode==Gesture.Approach?1.5f:ColorSelection?1.25f:TapLoopSeconds;
            float at=Elapsed%Mathf.Max(.5f,cycle),press=0;Vector2 offset=Vector2.zero;float first=.1f,interval=.22f;
            if(Mode==Gesture.Approach)
            {float lift=at<.45f?1-Smooth(.1f,.45f,at):Smooth(.55f,.85f,at);offset=handOffset*lift;press=1-lift;first=.45f;}
            else if(twice){press=DoublePress(at);first=.36f;interval=.2f;}
            else if(ColorSelection){float lift=ColorLift(at);offset=new Vector2(30,54)*lift;press=1-lift;first=.26f;}
            else
            {if(at<.22f)press=at<=.12f?Smooth(0,.1f,at):1-Smooth(.12f,.22f,at);offset=(handOffset+new Vector2(10,18))*(1-press);}
            PlaceHand(0,target+offset,false,1-.035f*press);pulse.rectTransform.anchoredPosition=new Vector2(target.x,-target.y);
            pulse.gameObject.SetActive(true);pulse.Sample(at,twice?2:1,first,interval);
        }
        void PlaceHand(int index,Vector2 tip,bool mirrored,float scale)
        {
            var hand=hands[index];var rt=hand.rectTransform;
            float artScale=Mode==Gesture.Pinch?1:handArtScale;
            Vector2 size=handSize*artScale,anchor=handTip*artScale;
            if(mirrored)anchor.x=size.x-anchor.x;
            Vector2 low=ToDesign(new Vector2(0,Screen.height))+Vector2.one*2,high=ToDesign(new Vector2(Screen.width,0))-Vector2.one*2;
            scale=Mathf.Min(scale,(tip.x-low.x)/anchor.x,(high.x-tip.x)/(size.x-anchor.x),(tip.y-low.y)/anchor.y,(high.y-tip.y)/(size.y-anchor.y));scale=Mathf.Max(.05f,scale);
            rt.sizeDelta=size;rt.pivot=new Vector2(anchor.x/size.x,1-anchor.y/size.y);GlitterUILayout.SetPivotPosition(rt,tip);rt.localScale=Vector3.one*scale;
            hand.uvRect=new Rect(mirrored?1:0,0,mirrored?-1:1,1);
        }
    }
}
