namespace Vysota
{
    // Append a new version on schema changes. Old names and IDs remain reserved.
    internal static class ContractHistory
    {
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
