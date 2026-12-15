namespace Vysota
{
    // Append a new version on schema changes. Old names and IDs remain reserved.
    internal static class ContractHistory
    {
        public const string AddedV19 = "3150e248 field/WorldState/SupplyReturns global::System.Collections.Generic.List<global::Vysota.Site>";
        public const string AddedV18 = @"61e99049 field/WorldState/CapyClock float
66c36a11 field/Worker/Emote byte
ab4873d1 field/WorldState/CapySpot global::UnityEngine.Vector3
e6f38003 server/CrewEmotes/PerformEmote static int choice
e7344348 field/Worker/EmoteTime float";
        public const string AddedV17 = @"5b0884e2 field/Beast/Loot int
6cbdbda5 field/FarmTrade/Raiders int
b899e351 field/Beast/RaidTarget int
caf78330 field/FarmWorks/Livery global::Vysota.CarStyle";
        public const string AddedV16 = @"10cda426 field/WorldState/Nudges int
29742ca5 server/CarHorn/Honk static
66e6bdc1 entity/TrailTile int
69b58980 field/HornBlast/Frightened ulong
83682f70 field/HornBlast/Car int
8bbed458 field/HornBlast/Origin global::UnityEngine.Vector3
9f26fe77 field/WorldState/Trails global::System.Collections.Generic.List<global::Vysota.TrailTile>
a8599084 field/WorldState/Horns global::System.Collections.Generic.List<global::Vysota.HornBlast>
bb1ee3b6 field/TrailTile/Wear global::Vysota.TrackedInts
ceb140d4 entity/HornBlast int
e61404de field/HornBlast/Start float";
        public const string AddedV15 = "7f201198 field/Worker/Steering short";
        public const string AddedV13 = @"9976034d field/FarmWorks/Equipment int
ca95996e field/FarmWorks/Meadow global::Vysota.TrackedInts";
        public const string AddedV12 = @"06b4f343 field/Worksite/Pos global::UnityEngine.Vector3
08567174 field/FarmTrade/Demand global::Vysota.TrackedInts
088562c4 field/FarmWorks/DriverRevision int
0ac134e4 field/FieldState/Watered int
0e2846f9 field/Worksite/Kind global::Vysota.BuildingKind
145231db field/Brood/Pilot ulong
1477895c field/FieldState/SourceEnd int
14f5815a field/FarmWorks/HomeMill global::Vysota.MillState
152c9dd2 field/Brood/Facility int
16fd9ff9 field/Brood/Contract int
192e3b60 field/MillState/Blocked bool
19d37b82 server/Freight/SetAutoLoad static bool enabled
1b9d9fc0 field/Brood/Progress float
2170384d field/MillState/Revision int
236313f1 field/FieldState/Straw int
23854d34 field/FarmTrade/Supply global::Vysota.TrackedInts
26cd693c field/Brood/Winch float
2aae1421 field/FishFarm/Batches global::System.Collections.Generic.List<global::Vysota.Brood>
2c0aea56 field/FieldState/Irrigation float
362d639e field/FarmTrade/Revision int
38daa3be entity/MillState component
399881db field/FarmTrade/LastAmount int
39c61223 server/Machinery/OperateMachine static global::Vysota.MachineAction action, int value, int revision
3b172801 server/Market/Exchange static global::Vysota.CounterAction operation, global::Vysota.ItemId item, int quantity, int quote, int revision
3cbd46e6 field/FishFarm/PremiumDay int
438fa465 field/FarmWorks/Cart global::Vysota.TrackedInts
44119c59 entity/FishFarm component
44c194d4 field/Brood/BookingDay int
49741d23 field/FarmTrade/Stock global::Vysota.TrackedInts
4bab7861 field/FarmWorks/Harvested int
4f96258f field/FarmTrade/EmptyTrip bool
4f96c1f4 field/FieldState/Manure int
4fb95188 field/Brood/Premium bool
50488b34 field/MillState/Remaining int
50d55147 field/FarmTrade/LastPay int
5dc05b96 field/WorldState/Fishery global::Vysota.FishFarm
6062a276 field/FishFarm/Lines int
60c2ba7d field/FishFarm/Sold int
6282dee9 entity/Worksite int
63cc355d field/FarmWorks/FirstCrop bool
641ee64d field/Brood/Lamp bool
64d35cae server/Freight/UpgradePlatform static int expected
65072f9c server/NurseryCycle/RaiseFish static int id, global::Vysota.BroodAction action, global::Vysota.FishLine line, int other, int expected, int revision, int quote
68a589c2 field/FarmTrade/Departures int
6925b938 field/FieldState/AutoWater bool
69c6ff4b field/FishFarm/LastPay int
6a38c00f entity/FarmWorks component
6e536498 field/FarmWorks/CartRevision int
6f158648 field/FarmTrade/LastItem global::Vysota.ItemId
6fcf3162 field/FarmWorks/Water int
7107d3d8 field/FarmWorks/Assist bool
7536f7b2 field/Brood/Followers int
78190a60 server/Milling/ProcessGrain static int id, global::Vysota.MillJob job, int number, int revision, int ledger
795e8f3b field/Worksite/Grant bool
7dc4030e field/FarmWorks/Seed global::Vysota.TrackedInts
7e5a6af1 field/FarmTrade/Engine int
84de080a field/FishFarm/Grown int
8525a8a5 server/Freight/LoadOrder static int expected, bool send
86861031 field/Brood/DistanceTime float
8721d1d5 field/FarmTrade/MarketRemaining float
890b102f field/FarmTrade/Level int
8c962ef6 field/FishFarm/Adopted int
8d255a20 field/FarmWorks/Bin global::Vysota.TrackedInts
8dcb187b field/FarmWorks/Puller ulong
8f83d32d field/FarmWorks/Tool global::Vysota.Implement
8f90b35b field/MillState/Job global::Vysota.MillJob
8fcf9ae8 field/FarmWorks/Grants int
90d83c68 field/WorldState/Trade global::Vysota.FarmTrade
9630c420 field/FarmWorks/Sown int
96de3a3f entity/FarmTrade component
9ba76105 field/MillState/Seconds float
9c86afb1 field/FarmTrade/Outgoing int
9ca8ec63 field/FarmTrade/LastTrade int
9cdcf5d6 field/FarmTrade/Hold bool
9ee849e8 field/FarmWorks/CartYaw float
a04a834b entity/Brood int
a1af538e field/Brood/Revision int
a7e316ed field/FarmWorks/Fertilizer int
a80d7381 field/Brood/Deep bool
a87ce225 field/Worksite/Batch int
aa33568d field/Worksite/Field global::Vysota.FieldState
ad272d82 field/FarmWorks/Grain int
addd59b2 field/FarmWorks/Kits int
ade63892 server/Construction/Rebuild static int id, global::UnityEngine.Vector3 point, int turn, int revision, bool demolish
b2b85eeb field/Brood/Stage global::Vysota.LifeStage
b3a47da9 field/FarmWorks/FromCart bool
b50c2a55 field/FarmWorks/Pour float
bbba3d83 field/FieldState/Pass global::Vysota.TrackedInts
bedea4fe field/FarmTrade/Period int
c271fc87 server/Fieldwork/Flood static int id, int revision
c4752086 server/Construction/Blueprint static global::Vysota.BuildingKind kind, global::UnityEngine.Vector3 point, int turn, int revision
c6e5cf4c field/FarmWorks/Buildings global::System.Collections.Generic.List<global::Vysota.Worksite>
cd9aca09 field/FishFarm/Delivered int
cdf96f09 field/Worksite/Mill global::Vysota.MillState
cf9ab1e6 server/Hauling/Haul static global::Vysota.HaulAction action, int revision
d12de638 field/Worksite/Turn int
d65a7c19 field/FarmWorks/Processed int
d9d0d1b9 field/FieldState/Growth global::Vysota.TrackedInts
e3c0f06a field/FarmWorks/Starter bool
e6321398 field/FarmWorks/PourAt global::UnityEngine.Vector3
e8135b9d field/Brood/Line global::Vysota.FishLine
e83dcf12 field/Brood/Center global::UnityEngine.Vector3
ecfb694e field/Brood/JoinTime float
edd437f5 field/FarmTrade/Dwell float
ef233fab field/FieldState/Revision int
efba92e4 field/WorldState/Works global::Vysota.FarmWorks
f09df991 field/FarmWorks/Lowered bool
f134f272 field/FarmWorks/GrowthClock float
f20a9e0e field/FarmTrade/Trend global::Vysota.TrackedInts
f2ba4fb7 field/FarmTrade/BarnSlots int
f3bf50eb field/Brood/Lesson bool
f66bc008 field/FarmWorks/CartAt global::UnityEngine.Vector3
f7e69b5c field/FieldState/Crop global::Vysota.TrackedInts
fb7d03a2 entity/FieldState component
fb943122 field/Worksite/Revision int
fe43ebfc field/FarmWorks/LayoutRevision int";

        public const string AddedV11 = @"064a2058 field/BusTrip/Facing float
1f0e9367 field/BusTrip/Passengers int
3ace3cfe field/WorldState/BusRuns global::System.Collections.Generic.List<global::Vysota.BusTrip>
6a871566 field/BusTrip/Elapsed float
78cf1150 entity/BusTrip int
c193e60e field/BusTrip/Stop global::UnityEngine.Vector3
c62805a7 field/BusTrip/Fan bool
ca56f652 field/BusTrip/Pickup bool
de513189 field/BusTrip/Yaw float";

        public const string AddedV10 = @"0146fb0f server/FarmObject/Interact entity int entityId, int zone, int action, int slot
188a1e74 field/InteractionBinding/Zone int
2a81301b server/FishBreeding/MountAtPen static int penId
2f0471a6 field/Worker/ActivitySlot int
426069a2 field/Worker/Activity global::Vysota.Access
477e7b83 field/Worker/OwnerId int
4872388e field/InteractionBinding/Slot int
5a92ad70 field/Worker/ActivityAction int
6ee73db1 entity/MechanicPoint component
6f238bf8 field/MechanicPoint/Key string
90dfa484 field/MechanicPoint/Local global::Vysota.FarmAnchor
9e390cfd field/InteractionBinding/Offset global::UnityEngine.Vector3
a90240cb field/MechanicPlacement/Settings global::Vysota.FarmMechanic
b72f4748 field/InteractionBinding/Action int
c0ffbb9a entity/InteractionBinding component
c11037d7 field/InteractionBinding/Range float
c66f1f04 server/FarmObject/ContinueInteraction entity int entityId, uint revision, int command, int value
ded84e70 field/MechanicPlacement/Bindings global::System.Collections.Generic.List<global::Vysota.InteractionBinding>
e5cb843b field/Worker/ActivityRevision uint
f8d7d7f9 field/MechanicPlacement/Points global::System.Collections.Generic.List<global::Vysota.MechanicPoint>";
        public const string RetiredV10 = "0473f3df 2e8ea673 3d4e484e 475e66e3 834ff5d2 a001cf64 cd81589c 1dabfede 35cf3b52 3afc8f1a 3e544557 836a2b90 83e7d43e 8bbca812 cd364993 d97eb892";
        public const string AddedV0F = @"0473f3df server/FarmObject/Operate entity int entityId, int action
0aad7d25 field/FarmLayout/Objects global::System.Collections.Generic.List<global::Vysota.MechanicPlacement>
2a2713a0 entity/MechanicPlacement component
427fa961 field/FarmObject/State global::Vysota.FarmMechanic
5ab97820 entity/FarmObject int
6c3559b0 field/MechanicPlacement/Kind uint
74e13f2c field/MechanicPlacement/Radius float
afb35146 field/WorldState/Objects global::System.Collections.Generic.List<global::Vysota.FarmObject>
f41fe60f field/MechanicPlacement/Frame global::Vysota.FarmAnchor";
        public const string AddedV0E = @"0a242de1 entity/FarmLayout component
2e8ea673 field/Worker/RailDepot int
2fa5bd79 field/FarmAnchor/Yaw float
3d4e484e field/FarmLayout/Bays global::System.Collections.Generic.List<global::Vysota.FarmAnchor>
475e66e3 field/FarmLayout/Benches global::System.Collections.Generic.List<global::Vysota.BenchSpot>
47958db2 entity/FarmAnchor component
5dcb8d3c field/FarmAnchor/Pos global::UnityEngine.Vector3
7995ca50 field/HomeYard/Places global::System.Collections.Generic.List<global::Vysota.FarmAnchor>
834ff5d2 field/FarmLayout/Stations global::System.Collections.Generic.List<global::Vysota.FarmAnchor>
9e0515c2 field/BenchSpot/Left global::UnityEngine.Vector3
a001cf64 field/FarmLayout/Wells global::System.Collections.Generic.List<global::Vysota.FarmAnchor>
a15bce27 field/HomeYard/Gate global::Vysota.FarmAnchor
c9db7004 field/WorldState/Layout global::Vysota.FarmLayout
cd81589c field/FarmLayout/Yards global::System.Collections.Generic.List<global::Vysota.HomeYard>
dc47ce2f field/BenchSpot/Right global::UnityEngine.Vector3
e1d825d3 entity/BenchSpot component
e2f43bcc field/BenchSpot/Lookout bool
f4a6320c entity/HomeYard component
f63d3306 field/WorldState/DispatchDepot int
fe1cff92 field/HomeYard/Kind global::Vysota.MountKind";
        public const string V0D = @"0208ea0d server/TractorActions/Tractor static global::UnityEngine.Vector3 landing
026a119c server/Progression/Study static int branch, byte count
069a2ce7 field/LeviathanStorm/Phase int
08a099a3 server/PackInventory/PackMove static int from, int to, bool half, global::Vysota.ItemStack source, global::Vysota.ItemStack destination
09fbcd68 field/Worker/LineTime float
0b6e38df server/SkyFishing/Reel static bool winding
0c8db11b field/WorldState/Seed int
0efc8df0 server/CrewActions/BuyCar static
1264a84c field/Worker/AttackCd float
16c6df15 field/Worker/DropSpeed float
18d4883e field/Beast/Radius float
1af6a794 field/Worker/Fan bool
1b2a54b3 server/CrewActions/Recall static int vehicle, byte island
1dabfede server/WellWinch/Winch static int degrees
1e0abe36 field/Site/Kind global::Vysota.SiteKind
1f171897 field/Career/Ledgers global::Vysota.TrackedInts
22b0210b server/Site/Produce entity int entityId, byte recipe
2309ce70 field/TractorState/Trick string
2322c553 field/Hatchery/Sparks int
264efacd field/Site/Cooldown float
26c24855 field/Worker/Reeling bool
284d08b1 field/Beast/Aim global::UnityEngine.Vector3
29b24fcb entity/TractorState component
2c1d6b73 field/WorldState/Bosses int
2ceb6f50 entity/LeviathanStorm component
2df861e1 field/TractorState/TowCar int
302b9ac6 field/CarStyle/Installed uint
30c5b737 field/Worker/Landed int
31311f47 field/WorldState/NoticeId int
31e10e46 field/LeviathanStorm/Clock float
31f4716d field/Worker/SlideLeft float
32121b63 field/Worker/FallTime float
323eb38e field/WorldState/Sites global::System.Collections.Generic.List<global::Vysota.Site>
3328f445 field/WorldState/Tamed byte
3390e467 field/WorldState/Kills int
3533b13a field/LeviathanStorm/Active bool
356b8b36 server/FarmCommands/Remove static int siteId, global::UnityEngine.Vector3 point
35c2d266 server/FishBreeding/FeedRoe static
35cf3b52 field/Worker/RailSeat int
36fcfd1c server/Combat/Attack static int beastId, global::UnityEngine.Vector3 point
38102cce field/Site/Pos global::UnityEngine.Vector3
3afc8f1a server/CrewActions/Sit static int seat
3afd1ba0 server/CrewActions/Voice static bool speaking
3e544557 server/TrainRiders/Rail static
3e835e33 entity/Hatchery component
4110f8fd field/Worker/Speaking bool
42b72282 field/TractorState/Multiplier int
4412c902 field/WorldState/Nursery global::Vysota.Hatchery
44b2f206 server/FishBreeding/SellRoe static
45773359 field/Hatchery/Roe int
4c399d90 entity/FishPen int
4c6c879b field/LeviathanStorm/Pending bool
4e877380 server/SkyFishing/Cast static int fish
4f32cae4 field/WorldState/Dispatch float
4ff56b91 field/ParkedCar/Auto bool
50612989 field/Beast/Timer float
51c44939 field/WorldState/Tractor global::Vysota.TractorState
53ad6924 field/Workshop/Rank int
556154a4 field/Worker/HookedBy ulong
55b92d39 field/Worker/Ride global::Vysota.MountKind
57039f60 field/FishPen/Kind global::Vysota.MountKind
582296b0 field/Career/Completed global::Vysota.TrackedInts
582fd6b9 field/Worker/Passenger bool
59441f37 server/FarmCommands/BuyIsland static int island
598cd440 field/Worker/FullBucket bool
5c225c47 field/Career/Level int
5d11af63 field/ParkedCar/Style global::Vysota.CarStyle
5f780db4 field/WorldState/Islands int
5ff63da7 field/Worker/Tension float
6060d61a server/FishBreeding/DismantlePen static int penId
61bd6ab4 field/FishPen/Pos global::UnityEngine.Vector3
61eea3fd field/TractorState/Combo int
63136a95 server/Production/BuildTable static int tableType, global::UnityEngine.Vector3 point
65c6f23c server/FarmCommands/Craft static global::Vysota.Tool tool
6695aeb3 field/Career/FreightCredit int
69bcc70b field/Worker/Pos global::UnityEngine.Vector3
6c8f5784 field/LeviathanStorm/Serial int
6f3357a5 server/Site/ChopTree entity int entityId
72333ee4 entity/Site int
7601639e field/Hatchery/Progress float
772e7641 field/WorldState/Phase global::Vysota.Phase
778882cd entity/Worker ulong
784b6c9b server/CrewActions/Skin static int skin
78a1d68a field/Worker/Water int
7bb1c1fa field/WorldState/NextId int
7d8d48a6 server/FishBreeding/Stock static int species
7edf8c84 entity/ParkedCar component
80c47199 field/TractorState/Score int
836a2b90 field/Worker/Flying bool
839f5728 server/SkyFishing/Mount static int species
83e7d43e field/Worker/WellId int
848831e8 entity/CarStyle component
877c56c2 field/TractorState/Links int
87a7e676 field/Worker/Yaw float
88ddaf85 field/WorldState/BossOrder int
8bbca812 field/Worker/Tractor bool
8cd460ae field/WorldState/Caught ulong
8ce0ac62 client/Notifications/ShowMessage static string message
8dd136f8 field/LeviathanStorm/Open bool
8dd38cc5 field/WorldState/Cars global::System.Collections.Generic.List<global::Vysota.ParkedCar>
92200bc2 server/RescueLines/Jump static
9346d602 field/Beast/Pos global::UnityEngine.Vector3
9393f4f4 field/ParkedCar/Pos global::UnityEngine.Vector3
942fb313 field/TractorState/Best int
94f780c3 field/Beast/Yaw float
94ff876e field/Career/Orders global::Vysota.TrackedInts
954f2d11 field/ParkedCar/Yaw float
9a0ee926 server/SkyFishing/Tame static int species
9cf5af07 field/Worker/Pitch float
9d472f07 field/Hatchery/Whales int
a0293ecc field/WorldState/Incursion float
a0c31885 server/FarmCommands/Use static int siteId, global::Vysota.Tool tool, global::UnityEngine.Vector3 point
a13394ba field/TractorState/Progress int
a41f84f9 field/Worker/Bite float
a43ca34c server/TractorActions/Tow static global::UnityEngine.Vector3 landing
a6348391 field/Worker/Respawn float
a65ab5e4 field/Worker/Hook int
a6e39d15 field/ParkedCar/Phase int
a6fc5c7b field/WorldState/Time float
a7dc4eed field/Workshop/Home global::Vysota.TrackedInts
ab41d5e1 entity/Career component
ab750020 field/Worker/Name string
ac8a3a92 server/FarmCommands/Sell static
ad4fb1bc field/TractorState/ComboTime float
aef2e31b field/Worker/Hp int
af3143e8 field/WorldState/Day int
b241265b field/WorldState/Wave int
b297634e entity/WorldState component
b3292a2e field/Worker/Bumped ulong
b49c0c99 server/SkyFishing/Cancel static
b6632a65 field/Worker/HurtCd float
ba44e8b6 entity/Workshop component
bc7bab7d field/Career/Skills global::Vysota.TrackedInts
bcce8924 field/Worker/SlideFrom int
bd1d863e field/Beast/Intent global::Vysota.Intent
bd7a8546 field/Career/Contracts int
be719b72 field/WorldState/Beasts global::System.Collections.Generic.List<global::Vysota.Beast>
beb7dc59 server/Forestry/PlantTree static global::UnityEngine.Vector3 point
bf7a63c4 field/Worker/Depth float
c4b12efb server/FishBreeding/BuildPen static int species, global::UnityEngine.Vector3 point
c52d9484 field/Worker/Pull float
c60c6449 field/Beast/Hurt float
ca3d2605 field/TractorState/Pos global::UnityEngine.Vector3
ca5d7120 field/WorldState/Career global::Vysota.Career
ca9b6572 field/Site/Watered bool
caed9048 field/LeviathanStorm/Spent ulong
cbf771a0 field/CarStyle/Collection ulong
cd1e1e37 server/RescueLines/Snag static ulong partnerId
cd364993 server/CrewActions/Slide static int direction
ce60937a field/Site/Crop global::Vysota.Tool
d0790024 field/TractorState/Yaw float
d0b7f2b0 field/Beast/Hp int
d14ad4c3 field/Site/Growth float
d171b014 field/Site/Tank int
d19c1e21 field/ParkedCar/Goal global::UnityEngine.Vector3
d22202a5 field/WorldState/Workers global::System.Collections.Generic.List<global::Vysota.Worker>
d23be9ea field/WorldState/Notice string
d2e7f4ed field/Site/Cuts int
d482782f field/Hatchery/Rank int
d497666c server/CrewActions/Flight static int vehicle, global::UnityEngine.Vector3 exit
d4dd1525 server/TractorActions/Trick static int trick
d537c217 server/PackInventory/SelectSlot static int slot
d5937571 field/Hatchery/Pens global::System.Collections.Generic.List<global::Vysota.FishPen>
d97eb892 field/Worker/Seat int
da9cd121 field/Worker/Grace float
dad11756 server/CrewActions/Passenger static int vehicle
db0bf8f3 field/WorldState/Workshop global::Vysota.Workshop
db85f9a1 field/Beast/Storm global::Vysota.LeviathanStorm
df9b5649 server/RescueLines/Struggle static
dfc0db06 field/Worker/Pack global::Vysota.Inventory
e11a9af2 field/WorldState/Money int
e16cd659 server/PackInventory/EquipSlot static int from, int slot, global::Vysota.ItemStack source, global::Vysota.ItemStack destination
e4aa2232 entity/Beast int
ed1e0e3a field/ParkedCar/BaseIsland int
eded6027 server/VehicleTuning/Tune static int slot, int group, int choice
f212d6f7 field/Career/XP int
f25655bb field/Worker/Car int
f7b796ae field/Beast/MaxHp int
f99d3d21 field/Worker/Struggles int
fb521f5a field/Beast/Kind global::Vysota.BeastKind
fe145098 field/Site/Table int
fe34179a field/Worker/Snag ulong
fec6b993 field/WorldState/Orders int";
    }
}
