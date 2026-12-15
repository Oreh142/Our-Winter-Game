#if VYSOTA_QA && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ReviewHarvest()
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-reviewHarvest");
            if(i<0)i=Array.IndexOf(args,"-reviewHomestead");
            if(i<0||i+1==args.Length)return;
            var game=FindAnyObjectByType<FarmGame>();
            var review=new FarmClient.HarvestReview(game.client,args[i+1]);
            bool fish=args.Contains("-nursery");
            bool escort=args.Contains("-escort");
            bool layout=args.Contains("-layout");
            if(args.Contains("-vacuum"))
            {
                game.StartCoroutine(game.RunReview("VACUUM",review.VacuumFight(args.Contains("-clip")),145));
                return;
            }
            if(args.Contains("-forage"))
            {
                game.StartCoroutine(game.RunReview("FORAGE",review.Supplies()));
                return;
            }
            if(args.Contains("-vibe"))
            {
                game.StartCoroutine(game.RunReview("VIBE",review.Vibe(),150));
                return;
            }
            if(args.Contains("-raid"))
            {
                game.StartCoroutine(game.RunReview("RAID",review.FarmAttack(),120));
                return;
            }
            if(args.Contains("-routes"))
            {
                game.StartCoroutine(game.RunReview("ROUTES",review.Routes(),125));
                return;
            }
            if(args.Contains("-driving"))
            {
                game.StartCoroutine(game.RunReview("DRIVING",review.VehicleViews(),args.Contains("-steering-clip")?240:100));
                return;
            }
            if(args.Contains("-plough"))
            {
                game.StartCoroutine(game.RunReview("PLOUGH",review.Ploughing(),126));
                return;
            }
            if(args.Contains("-first-haul"))
            {
                game.StartCoroutine(game.RunReview("FIRST HAUL",review.FirstHaul(),195));
                return;
            }
            if(args.Contains("-furnish"))
            {
                game.StartCoroutine(game.RunReview("FURNISH",review.Furnish(),182));
                return;
            }
            if(args.Contains("-irrigation"))
            {
                game.StartCoroutine(game.RunReview("IRRIGATION",review.Sprinkler(),80));
                return;
            }
            if(args.Contains("-meadow"))
            {
                game.StartCoroutine(game.RunReview("MEADOW",review.WildGarden()));
                return;
            }
            bool market=args.Contains("-market");
            if(market)
            {
                game.StartCoroutine(game.RunReview("MARKET",review.MarketDay()));
                return;
            }
            game.StartCoroutine(game.RunReview(escort?"ESCORT":layout?"LAYOUT":fish?"NURSERY":"HARVEST",
                escort?review.Escort():layout?review.Layout():fish?review.Nursery():review.BuildAndSell()));
        }
    }

    public sealed partial class FarmClient
    {
        internal sealed partial class HarvestReview
        {
            readonly FarmClient c;
            readonly Keyboard keys;
            readonly Gamepad pad;
            readonly Mouse mouse;
            readonly string path;
            readonly WaitForSecondsRealtime wait=new(.38f);
            StationUI ui=>c.ui;
            OfficeView office=>(OfficeView)ui.view;
            WorkshopView shop=>(WorkshopView)ui.view;
            WorldState w=>c.session.World;
            Worker p=>c.session.Me;
            FarmWorks a=>w.Works;
            FarmTrade board=>w.Trade;
            internal HarvestReview(FarmClient owner,string folder)
            {
                c=owner;path=folder;Directory.CreateDirectory(path);
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                keys=InputSystem.AddDevice<Keyboard>();pad=InputSystem.AddDevice<Gamepad>();mouse=InputSystem.AddDevice<Mouse>();
                c.Inputs.UseReviewDevices(keys,pad,mouse);
                c.saveDirectory=Directory.CreateDirectory(Path.Combine(path,Guid.NewGuid().ToString("N"))).FullName;
            }
            void Start()
            {
                c.seed=941;
                c.OpenSlot(Mode.Solo,1);
                c.session.Tick(19);
                w.Time=123;
                Debug.Log("FARM REVIEW "+Screen.width+"x"+Screen.height+" canvas "+ui.Canvas.rect+" cabin "+p.OnBus);
            }
            void Check(bool ok,string label)
            {
                if(!ok)throw new InvalidOperationException("Farm review "+label+" | "+ui.page+" | "+p.Pos+" | "+p.Activity);
            }
            void Act(IServerCall command)
            {
                var result=FarmCommands.Evaluate(w,p.Id,command);
                Check(result.Allowed,command+"   "+result.Hint);
                c.session.Do(command);
            }
            void Stand(V pos,float yaw=0,float tilt=12)
            {
                p.Pos=pos;p.Yaw=yaw;p.Pitch=tilt;c.Teleport(p);c.uiRefresh=0;
                Physics.SyncTransforms();
            }
            void Press(params Key[] input)=>InputSystem.QueueStateEvent(keys,new KeyboardState(input));
            void Pad(GamepadButton b)=>InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(b));
            void PadUp()=>InputSystem.QueueStateEvent(pad,new GamepadState());
            void Pointer(Vector2 pos,bool down=false)=>InputSystem.QueueStateEvent(mouse,
                new MouseState{position=pos,delta=pos-mouse.position.ReadValue()}.WithButton(MouseButton.Left,down));
            Vector2 Point(Component b)
            {
                var tr=(RectTransform)b.transform;
                return RectTransformUtility.WorldToScreenPoint(ui.Canvas.GetComponent<Canvas>().worldCamera,tr.TransformPoint(tr.rect.center));
            }
            Vector2 WorldPoint(V pos)
            {
                V at=c.cam.WorldToViewportPoint(pos);
                return new Vector2(at.x*Screen.width,at.y*Screen.height);
            }
            void Button(Button b)
            {
                Check(b&&b.gameObject.activeInHierarchy&&b.interactable,"disabled "+b.name+" "+b.GetComponentInChildren<TMP_Text>().text);
                b.onClick.Invoke();
            }
            void Shot(string id)
            {
                Canvas.ForceUpdateCanvases();
                c.visual.SavePhoto(Path.Combine(path,id+".png"));
                foreach(var label in ui.Canvas.GetComponentsInChildren<TMP_Text>())
                {
                    if(label.text.Length==0)continue;
                    if(label.text.Contains("{0")||label.text.Contains("{1")||label.text.Contains("\\")||
                        label.text.Contains("·")||label.text.Contains("•"))
                        throw new InvalidOperationException("Unformatted text in "+id+": "+label.text);
                    if(label.isTextOverflowing||label.isTextTruncated)
                        Debug.LogWarning("FARM CLIP "+id+" "+label.name+" "+label.text.Replace("\n"," | "));
                }
                Debug.Log("FARM SHOT "+id+" "+p.Pos+" "+ui.page);
            }
            void Panorama(string id,V eye,V target,float fov=50)
            {
                bool restore=ui.hud&&ui.hud.gameObject.activeSelf;
                bool hidden=c.art.HideHands;
                c.art.HideHands=true;c.art.Tick(w,p.Id,0,0);
                if(ui.hud)ui.hud.gameObject.SetActive(false);
                if(ui.toast)ui.toast.gameObject.SetActive(false);
                var tr=c.cam.transform;var pos=tr.position;var rot=tr.rotation;
                float previous=c.cam.fieldOfView;
                tr.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));c.cam.fieldOfView=fov;
                Shot(id);
                tr.SetPositionAndRotation(pos,rot);c.cam.fieldOfView=previous;
                c.art.HideHands=hidden;
                if(restore)ui.hud.gameObject.SetActive(true);
            }

            internal IEnumerator MarketDay()
            {
                Start();
                Stand(Freight.Warehouse(w)+V.back*3.6f);
                w.Money=1000;
                w.Nursery.Roe=2;
                yield return wait;
                Press(Key.E);yield return null;Press();yield return wait;
                Check(ui.Managing&&ui.Office.Current==OfficeTab.Warehouse,"stockroom");
                Button(office.Tabs[2]);
                // Reserve one bundle before the train arrives. The player can withdraw
                // it manually, but an incidental market sale must be impossible.
                int money=w.Money;
                int price=Market.Quote(board,ItemId.Rye,2,true);
                Button(office.Steps[2]);Button(office.Tasks[2]);yield return wait;
                Check(board.Stored(ItemId.Rye)==2&&w.Money==money-price&&!office.Tasks[3].interactable,"reserve");
                Shot("81-reserved");
                int rye=p.Pack[ItemId.Rye];
                Button(office.Tabs[1]);Button(office.Tasks[1]);yield return wait;
                Check(board.Stored(ItemId.Rye)==1&&p.Pack[ItemId.Rye]==rye+1,"withdraw");
                Button(office.Tasks[0]);yield return wait;
                Check(board.Stored(ItemId.Rye)==2&&p.Pack[ItemId.Rye]==rye&&w.Money==money-price,"redeposit");
                Button(office.Tasks[3]);yield return null;
                Check(ui.Office.Current==OfficeTab.Exchange,"trade from stockroom");
                Button(office.Next);Button(office.Rows[2]);yield return null;
                const ItemId id=ItemId.Feed;
                Check(office.Title.text==Loc.Item(id),"feed listing");
                int units=board.Available(id);
                money=w.Money;
                int rate=Market.Index(board,id);
                price=Market.Quote(board,id,units,true);
                Button(office.Steps[4]);yield return null;
                Check(office.Amount.text==units.ToString(),"max stock");
                Shot("82-lot");
                Button(office.Tasks[2]);yield return wait;
                Check(board.Stored(id)==units&&board.Available(id)==0&&w.Money==money-price&&
                    !office.Tasks[2].interactable&&Market.Index(board,id)>rate,"supply exhausted");
                Shot("83-shortage");
                int revenue=Market.Quote(board,id,units);
                Button(office.Tasks[3]);yield return wait;
                Check(w.Money==money-price+revenue&&w.Money<money&&board.Stored(id)==0&&
                    Market.Index(board,id)==rate,"sale after depletion");
                Button(office.Rows[2]);yield return null;
                int inPack=p.Pack[id];
                Button(office.Tasks[0]);yield return wait;
                Check(p.Pack[id]==inPack+1,"buy to bag");
                Button(office.Tasks[1]);yield return wait;
                Check(p.Pack[id]==inPack&&Market.Index(board,id)==rate,"sell from bag");
                Button(office.Next);yield return null;Shot("84-materials");
                Button(office.Next);yield return null;Shot("85-roe");
                Check(!office.Tasks[0].gameObject.activeSelf&&!office.Next.gameObject.activeSelf,"roe sell only");
                Button(office.Tasks[1]);yield return wait;
                Check(w.Nursery.Roe==1,"roe sale");
                int period=board.Period;
                c.session.Tick(board.MarketRemaining+.3f);yield return wait;
                Check(board.Period==period+1,"price update");
                for(int i=0;i<3;i++)Button(office.Previous);
                Button(office.Rows[5]);Button(office.Steps[3]);yield return wait;
                Shot("86-outlook");
                c.End(false);
                yield return null;
            }

            internal IEnumerator BuildAndSell()
            {
                Start();yield return wait;
                Check(!p.OnBus&&p.Activity==0,"arrival");
                for(int i=0;i<Inventory.Hotbar;i++)
                {
                    Press(Key.Digit1+i);yield return null;Press();yield return null;
                    Check(p.Pack.ActiveSlot==i,"digit "+(i+1));
                }
                for(int i=Inventory.Hotbar-1;i>=0;i--)
                {
                    Press(Key.Numpad1+i);yield return null;Press();yield return null;
                    Check(p.Pack.ActiveSlot==i,"numpad "+(i+1));
                }
                Press(Key.Tab);yield return null;Press();yield return wait;
                Check(ui.page==StationUI.Page.Recipes,"pack open");
                var recipes=(RecipesView)ui.view;
                int wood=p.Pack.Find(ItemId.Wood);
                Check(wood>=0,"starter wood");
                var from=p.Pack[wood];var previous=p.Pack[0];
                Pointer(Point(recipes.Cells[wood].Frame));yield return null;yield return null;
                Press(Key.Digit1);yield return null;Press();yield return wait;
                Check(p.Pack[0]==from&&p.Pack[wood]==previous,"hover move to first");
                Shot("00-belt");
                Press(Key.Numpad1);yield return null;Press();yield return wait;
                Check(p.Pack[0]==previous&&p.Pack[wood]==from,"hover undo");
                Press(Key.Tab);yield return null;Press();yield return wait;
                Check(ui.page==StationUI.Page.None&&p.Pack.ActiveSlot==0&&p.Pack.Held.Id==ItemId.Sickle,"sickle shortcut");
                Debug.Log("BELT REVIEW PASS | 1-9, Num1-Num9, pack exchange");
                foreach(var step in Tap(Key.Tab))yield return step;
                Button(((RecipesView)ui.view).Garage);yield return wait;
                Shot("00-car");
                Button(((GarageView)ui.view).TuneCar[0]);yield return wait;
                var tuning=(TuningView)ui.view;
                var carTexture=tuning.TuningImage.GetComponent<RawImage>().texture;
                var disk=GameObject.Find("Bay 54/Turntable").transform;
                float old=disk.eulerAngles.y;
                var pivot=Point(tuning.TuningImage);
                Pointer(pivot);yield return null;Pointer(pivot,true);yield return null;
                for(int j=1;j<=6;j++){Pointer(pivot+Vector2.right*(j*18),true);yield return null;}
                Pointer(pivot+Vector2.right*108);yield return wait;
                Check(carTexture&&Mathf.Abs(Mathf.DeltaAngle(old,disk.eulerAngles.y))>19,"car turntable drag");
                Button(tuning.Actions[5]);yield return wait;
                Shot("00-tuning");
                Button(tuning.Actions[22]);yield return wait;
                Check(!carTexture&&!disk,"car preview released");
                Button(((GarageView)ui.view).Farm);yield return wait;
                Check(ui.Managing&&ui.Office.Current==OfficeTab.Machines,"garage page to fleet");
                c.Resume();yield return wait;
                foreach(var step in Tap(Key.Tab))yield return step;
                Button(((RecipesView)ui.view).Hatchery);yield return wait;
                Shot("00-fish");
                Button(((HatcheryView)ui.view).BuildPens[1]);yield return wait;
                Check(ui.InWorkshop&&shop.Name.text==Loc.Item(ItemId.WhalePen),"yard recipe");
                Shot("00-pen");
                c.Resume();yield return wait;
                Shot("01-start");
                Panorama("02-island",new V(6,123,-87),V.zero,51);
                Check(!a.HasTractor&&!a.HasCart,"garage locked");
                foreach(var step in Tap(Key.B))yield return step;
                Check(ui.InWorkshop,"open catalog");
                Shot("03-recipes");
                Button(shop.Stations[0]);Button(shop.Recipes[2]);yield return wait;
                Shot("04-barn");
                Check(shop.Name.text==Loc.Item(ItemId.BarnKit),"woodshop outputs");
                Button(shop.Ingredients[0]);yield return wait;
                Shot("05-frame");
                Button(shop.Back);yield return wait;
                Check(shop.Name.text==Loc.Item(ItemId.BarnKit),"follow ingredient");
                Button(shop.Create);yield return wait;
                Check(!ui.Blocked&&ui.Office.Destination.HasValue,"find workbench");
                Shot("06-route");
                Stand(WorldQuery.FindSite(w,w.Workshop.Home[0]).Pos+V.back*2);yield return wait;
                p.Pack.TryAdd(ItemId.Boards,4);p.Pack.TryAdd(ItemId.Frame);
                foreach(var step in Tap(Key.B))yield return step;
                Button(shop.Stations[0]);Button(shop.Recipes[2]);yield return wait;
                Shot("07-ready");
                foreach(var step in ClickAt(Point(shop.Create)))yield return step;
                Check(p.Pack[ItemId.BarnKit]==1,"make barn");
                Shot("08-take");
                foreach(var step in ClickAt(Point(shop.Take)))yield return step;
                Check(p.Pack.Held.Id==ItemId.BarnKit&&!ui.Blocked,"take kit");
                V point=new V(0,0,-39);
                Stand(point+V.back*5.4f,0,17);yield return wait;
                foreach(var step in AimAt(point))yield return step;
                Shot("09-preview");
                foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                Check(a.Buildings.Count==1&&a.Buildings[0].Pos==point,"barn on ground");
                Check(p.Pack[0]==previous&&p.Pack.Held.Id==ItemId.Sickle,"tool returned to belt");
                Shot("10-placed");
                w.Money=450;
                Stand(TractorActions.TractorHome+V.left*2.85f,90,8);yield return wait;
                Shot("11-yard");
                foreach(var step in Tap(Key.F))yield return step;
                Check(ui.Managing&&ui.Office.Current==OfficeTab.Machines,"garage");
                Shot("12-buy");
                int money=w.Money;
                foreach(var step in ClickAt(Point(office.Tasks[0])))yield return step;
                Check(a.HasTractor&&w.Money==money-Machinery.Cost(0)&&a.Tool==Implement.None,"buy bare tractor");
                Shot("13-bare");
                Button(office.Rows[(int)Implement.Header]);yield return wait;
                Shot("14-header");
                Button(office.Tasks[0]);yield return wait;
                Check(a.Owns(Implement.Header)&&a.Tool==Implement.None,"buy header");
                Shot("15-fit");
                Button(office.Tasks[0]);yield return wait;
                Check(a.Tool==Implement.Header,"fit in garage");
                Shot("16-ready");
                foreach(var step in Tap(Key.F))yield return step;
                Shot("17-tractor");
                foreach(var step in Tap(Key.E))yield return step;
                Check(p.Tractor,"enter newly purchased tractor");
                Shot("18-drive");
                foreach(var step in Tap(Key.R))yield return step;
                Check(a.Lowered,"lower header");
                foreach(var step in Tap(Key.R))yield return step;
                Check(!a.Lowered,"raise header");
                foreach(var step in Tap(Key.E))yield return step;
                Check(!p.Tractor,"leave tractor");
                c.Save();
                c.End(false);yield return wait;
                c.OpenSlot(Mode.Solo,1);yield return wait;
                Check(a.Buildings.Count==1&&a.HasTractor&&a.Tool==Implement.Header&&!a.HasCart,"reload");
                c.End(false);
                yield return null;
            }
        }
    }
}
#endif
