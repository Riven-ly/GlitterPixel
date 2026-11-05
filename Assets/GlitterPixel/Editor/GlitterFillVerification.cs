using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterFillVerification
    {
        const string Root="work/glitter-pixel/verification/";
        [Serializable] class Payload
        {
            public string artwork,bits;
            public int width,height,group,seed,visible;
            public int[] groups,counts,order;
        }
        [Serializable] class Cases{public Case[] cases;}
        [Serializable] class Case
        {
            public string name,artwork,expectedBits;
            public int seed;
            public int[] beforeOrder,expectedTargets,expectedOrder,expectedCounts;
        }
        [MenuItem("Glitter Pixel/Verification/06 Export current fill input")]
        public static void Export()
        {
            var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();
            if(!EditorApplication.isPlaying||app==null||app.InputBlocked||!app.gamePage.activeInHierarchy)
                throw new InvalidOperationException("06 requires the existing visible gameplay page.");
            var state=app.State;if(state.Count!=state.Visible)throw new InvalidOperationException("Wait for the current fill to arrive.");
            int group=app.Selected>=0&&!state.IsComplete(app.Selected)?app.Selected:state.NextGroup(-1);
            if(group<0)throw new InvalidOperationException("The current board is complete.");
            if(app.Selected!=group)app.SelectGroup(group,true);
            var b=state.Board;int seed=b.Pixels[group].First(state.CanFill);byte[] bits=new byte[(b.Groups.Length+7)>>3];
            for(int i=0;i<state.Committed.Length;i++)if(state.Committed[i])bits[i>>3]|=(byte)(1<<(i&7));
            var p=new Payload{artwork=app.Levels[app.LevelIndex].artwork_id,width=b.Width,height=b.Height,group=group,seed=seed,visible=state.Visible,
                groups=b.Groups.Select(g=>(int)g).ToArray(),counts=(int[])state.GroupCount.Clone(),order=state.Order.ToArray(),bits=Convert.ToBase64String(bits)};
            Directory.CreateDirectory(Root);File.WriteAllText(Root+"06-fill-input.json",JsonUtility.ToJson(p));
            if(File.Exists(GlitterPlayer.SavePath))File.Copy(GlitterPlayer.SavePath,Root+"06-player-before.json",true);
            Debug.Log("[GlitterPixel 06] Existing fill state exported; no cells filled or save reset.");
        }
        [MenuItem("Glitter Pixel/Verification/06 Check original fill and observe")]
        public static void Verify()
        {
            var cases=JsonUtility.FromJson<Cases>(File.ReadAllText(Root+"06-original-fill.json"));
            foreach(var c in cases.cases)
            {
                var b=GlitterBoard.Load(c.artwork);var state=new GlitterState(b,c.beforeOrder);
                var targets=GlitterRules.Connected(state,c.seed);
                Require(targets.SequenceEqual(c.expectedTargets),c.name+" BFS order");
                foreach(int i in targets)state.Commit(i);
                Require(state.Order.SequenceEqual(c.expectedOrder)&&state.GroupCount.SequenceEqual(c.expectedCounts),c.name+" logical commit");
                byte[] bits=new byte[(b.Groups.Length+7)>>3];for(int i=0;i<state.Committed.Length;i++)if(state.Committed[i])bits[i>>3]|=(byte)(1<<(i&7));
                Require(Convert.ToBase64String(bits)==c.expectedBits,c.name+" committed bitmap");
                Require(state.Visible==c.beforeOrder.Length,c.name+" visible count changed before arrival");
                foreach(int i in targets)state.Commit(i);
                Require(state.Count==c.expectedOrder.Length,c.name+" duplicate commit changed count");
            }
            var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();var actual=cases.cases[0];
            Require(EditorApplication.isPlaying&&app.gamePage.activeInHierarchy&&!app.InputBlocked,"Actual gameplay is unavailable");
            Require(app.Levels[app.LevelIndex].artwork_id==actual.artwork&&app.State.Order.SequenceEqual(actual.beforeOrder),"Current state changed since export; do not use stale evidence");
            Require(app.Player.skin=="gem"&&app.Player.gemVariant=="single","The scheduling observation is for the single Gem presenter; other presenters are verified in their own items.");
            var observer=app.gameObject.AddComponent<GlitterFillObservation>();
            observer.Begin(app,actual.seed,actual.expectedTargets,actual.expectedOrder,actual.expectedCounts);
            File.WriteAllText(Root+"06-fill-logic-result.json","{\"originalBfsOrderEqual\":true,\"committedBitmapEqual\":true,\"committedOrderEqual\":true,\"precommitDidNotAdvanceVisible\":true,\"duplicateCommitIgnored\":true}");
        }
        static void Require(bool value,string message){if(!value)throw new InvalidDataException("[GlitterPixel 06] "+message);}
        [Serializable] class FlightRow{public int id,order;public float time;}
        [Serializable] class FlightFixture{public FlightRow[] rows;public int[] expected;}
        [MenuItem("Glitter Pixel/Verification/06 Check original flight order")]
        public static void VerifyFlightOrder()
        {
            var fixture=JsonUtility.FromJson<FlightFixture>(File.ReadAllText(Root+"06-original-flight-order.json"));
            var events=fixture.rows.Select(r=>new GlitterFlight{cell=r.id,sequence=r.order,launch=r.time}).ToList();
            events.Sort(GlitterRules.CompareFlights);Require(events.Select(e=>e.cell).SequenceEqual(fixture.expected),"same-frame / approximate-time callback order");
            File.WriteAllText(Root+"06-flight-order-result.json","{\"matchesOriginalComparator\":true,\"scope\":\"same-frame and approximately equal times from original GDScript comparator\"}");
            Debug.Log("[GlitterPixel 06] Queue ordering matches original GDScript comparator.");
        }
        [Serializable] class LastCellFixture
        {
            public string artwork;public int[] beforeOrder;public int last,beforeCount,afterCount,groupsBeforeArrival,levelsBeforeArrival,groupsAfterArrival,levelsBeforeFinalDrain,levelsAfterFinalDrain;
            public bool logicalCompleteAfterCommit;
        }
        [MenuItem("Glitter Pixel/Verification/06 Check last cell and recovery ledger")]
        public static void VerifyLastCell()
        {
            var f=JsonUtility.FromJson<LastCellFixture>(File.ReadAllText(Root+"06-original-last-cell.json"));
            Require(f.groupsBeforeArrival==0&&f.levelsBeforeArrival==0&&f.groupsAfterArrival==1&&f.levelsBeforeFinalDrain==0&&f.levelsAfterFinalDrain==1,"Original notification gate fixture");
            var state=new GlitterState(GlitterBoard.Load(f.artwork),f.beforeOrder);Require(state.Count==f.beforeCount,"last-cell initial count");
            state.Commit(f.last);Require(state.Complete==f.logicalCompleteAfterCommit&&state.Count==f.afterCount&&state.Visible==f.beforeCount,"last-cell precommit / visible gate");
            Require(state.Arrive(f.last)&&!state.Arrive(f.last)&&state.Visible==f.afterCount,"last-cell arrival idempotency");
            var config=GlitterConfig.Load();var player=new GlitterPlayer{coins=config.InitialCoins,currentLevel=0};var record=new GlitterLevelSave{id="level_001",artwork=f.artwork};
            Require(player.RecordCompletion(record,0,100,config.NormalLevelCoinReward),"recovered completion was not recorded");
            Require(!player.RecordCompletion(record,0,100,config.NormalLevelCoinReward)&&player.coins==config.InitialCoins+config.NormalLevelCoinReward&&player.currentLevel==1,"completion recovery duplicated reward or failed to advance");
            File.WriteAllText(Root+"06-last-cell-result.json","{\"originalNotificationGateObserved\":true,\"lastCellPrecommitVisibleGateMatches\":true,\"repeatedArrivalIgnored\":true,\"recoveryRewardIdempotent\":true,\"scope\":\"model and in-memory ledger only; final UI sequence remains item 19\"}");
            Debug.Log("[GlitterPixel 06] Last-cell model and in-memory recovery ledger passed; no user save was modified.");
        }
    }
}
