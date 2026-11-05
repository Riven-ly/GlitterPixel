using System;
using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    // Distance ties follow Godot 4.7.2 SortArray, including its two sorting passes in the original game.
    // Port of core/templates/sort_array.h (MIT); notice is in ThirdParty/Godot-SortArray-LICENSE.txt.
    public sealed class GlitterBombOrder
    {
        readonly List<int> cells;readonly GlitterBoard board;readonly Vector2Int origin;
        GlitterBombOrder(List<int> values,GlitterBoard data,Vector2Int center){cells=values;board=data;origin=center;}
        bool Less(int a,int b)=>(board.Cell(a)-origin).sqrMagnitude<(board.Cell(b)-origin).sqrMagnitude;
        void Swap(int a,int b){int v=cells[a];cells[a]=cells[b];cells[b]=v;}
        int Median(int a,int b,int c)
        {if(Less(cells[a],cells[b]))return Less(cells[b],cells[c])?b:Less(cells[a],cells[c])?c:a;return Less(cells[a],cells[c])?a:Less(cells[b],cells[c])?c:b;}
        int Partition(int first,int last,int pivot)
        {
            int location=pivot;
            while(true)
            {
                while(first!=pivot&&Less(cells[first],cells[location]))first++;
                last--;while(last!=pivot&&Less(cells[location],cells[last]))last--;
                if(first>=last)return first;
                if(location==first)location=last;else if(location==last)location=first;
                Swap(first,last);first++;
            }
        }
        void PushHeap(int first,int hole,int top,int value)
        {
            int parent=(hole-1)/2;
            while(hole>top&&Less(cells[first+parent],value)){cells[first+hole]=cells[first+parent];hole=parent;parent=(hole-1)/2;}
            cells[first+hole]=value;
        }
        void AdjustHeap(int first,int hole,int length,int value)
        {
            int top=hole,second=2*hole+2;
            while(second<length){if(Less(cells[first+second],cells[first+second-1]))second--;cells[first+hole]=cells[first+second];hole=second;second=2*(second+1);}
            if(second==length){cells[first+hole]=cells[first+second-1];hole=second-1;}
            PushHeap(first,hole,top,value);
        }
        void HeapSort(int first,int last)
        {
            int length=last-first;for(int parent=(length-2)/2;parent>=0;parent--)AdjustHeap(first,parent,length,cells[first+parent]);
            while(last-first>1){int value=cells[last-1];cells[last-1]=cells[first];AdjustHeap(first,0,last-first-1,value);last--;}
        }
        void IntroSort(int first,int last,int depth)
        {
            while(last-first>16)
            {
                if(depth==0){HeapSort(first,last);return;}depth--;
                int cut=Partition(first,last,Median(first,first+(last-first)/2,last-1));IntroSort(cut,last,depth);last=cut;
            }
        }
        void Insert(int first,int last)
        {
            int value=cells[last];
            if(Less(value,cells[first])){for(int i=last;i>first;i--)cells[i]=cells[i-1];cells[first]=value;}
            else UnguardedInsert(last,value);
        }
        void UnguardedInsert(int last,int value)
        {int next=last-1;while(Less(value,cells[next])){cells[last]=cells[next];last=next;next--;}cells[last]=value;}
        public static void Sort(List<int> cells,GlitterBoard board,Vector2Int origin)
        {
            if(cells.Count==0)return;var sort=new GlitterBombOrder(cells,board,origin);int log=0;for(int n=cells.Count;n!=1;n>>=1)log++;
            sort.IntroSort(0,cells.Count,log*2);int limit=Math.Min(16,cells.Count);
            for(int i=1;i<limit;i++)sort.Insert(0,i);for(int i=16;i<cells.Count;i++)sort.UnguardedInsert(i,cells[i]);
        }
    }
    public sealed class GlitterBombWave
    {
        public Vector2Int origin;public List<int> cells;public int head;public float started;public Vector2 source;
        public static float RadiusAt(float age){float t=Mathf.Clamp01(age/.44f);return 8*(1-(1-t)*(1-t));}
    }
}
