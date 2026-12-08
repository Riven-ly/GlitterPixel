using System;
using System.Collections.Generic;
using UnityEngine;
namespace GlitterPixel
{
    [Serializable] public sealed class GlitterFlight
    {
        [NonSerialized] public List<int> arrivalBatch;
        public int cell,group;public long sequence;public float launch,size;public Vector2 source;public Color color;public bool visible=true,effect=true,tailLimited,shine;
    }
    public sealed class GlitterThread
    {
        public int group,arrived;public List<int> cells;public float started,interval,startSize,arcSign,retractAt=-1;public Vector2 head,source,lastOrigin;public GlitterThreadRequest request;
    }
    public sealed class GlitterThreadRequest {public int group,remaining;public List<int> overflow;public bool tailScheduled;}

}
