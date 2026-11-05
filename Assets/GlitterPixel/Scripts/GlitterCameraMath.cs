using UnityEngine;
namespace GlitterPixel
{
    public static class GlitterCameraMath
    {
        // board_controller.gd:2345,2352. Distances are measured in board cells.
        public static float RubberDistance(float distance,float limit)
            =>distance<=0||limit<=0?0:limit*(1-1/(distance*.55f/limit+1));
        public static Vector2 Elastic(Vector2 raw,Vector4 bounds,Vector2 limit)
        {
            float Axis(float value,float low,float high,float maximum)
            {
                if(Mathf.Abs(high-low)<=.0001f)return low;
                if(value<low)return low-RubberDistance(low-value,maximum);
                if(value>high)return high+RubberDistance(value-high,maximum);
                return value;
            }
            return new Vector2(Axis(raw.x,bounds.x,bounds.z,limit.x),Axis(raw.y,bounds.y,bounds.w,limit.y));
        }
        public static Vector2 Rebound(Vector2 start,Vector2 end,float seconds)
        {float t=Mathf.Clamp01(seconds/.12f);return Vector2.Lerp(start,end,1-Mathf.Pow(1-t,3));}
        public static float BorderAlpha(float scale,float max)
        {
            float range=max-.9f,progress=range>.0001f?Mathf.Clamp01((scale-.9f)/range):0;
            return Mathf.Lerp(.95f,.8f,Mathf.Clamp01((progress-.05f)/.15f));
        }
    }
}
