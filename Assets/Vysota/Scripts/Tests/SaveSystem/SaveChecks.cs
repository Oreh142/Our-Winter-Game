using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    internal static class SaveChecks
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException("Save: "+detail);
        }

        static void Upgrade(string path,bool isV0E)
        {
            // Actual files produced by the 0E and 0F writers.
            const string oldest =
                "H4sIAAAAAAAACp2UPUjDQBTH79LvVmtazSTo4uCg0sHBRb3gIM4WQXBQsKMo2snFghSqS1116qhQpIvopKng4iA6Ci6Cuzh" +
                "YV5O8d5fm41LxQcjde7/7v/dyd8kur64crL2dN38mD2c3MpXiU71YHX69zn08drZfZrYSt1OflFIijNIYCbOQsCQUtoISKg" +
                "m1DHg3DBkhlio+1aQVcxQQZm10tPlqr6NieAniJZiX0D0O5nYohHbGm7bvfX9Cp2enV87kcvHLzjhaPdLJzciDmLg/TE2Ht" +
                "ixfA0skjMtTnsvpH0iP0/wiWBqxNRTA3M5j89FE790Hw2cXERPQPBuIM3eV3RE0xe2p6RLOzEGigekdrn7/PRcFzrjzYdQF" +
                "x5CbD9YTRykOHGPBnLAELCrgt2aGhEtCL5wjbQmXwiJQZ0fGpUHPQK4i4zKoh/F1GdcHevyKSPX6Qa+A+yXtNwt6nJP2O4B" +
                "5GUyl/aqQ10CuJuNyoKfqPfTyoMd6cYPE3jvW9oXd3BBwquCUYE4Dju8bHHDHfPcNHC0GM3GtRGx6wR7J/6NhtonvJW9S5f" +
                "nE1hvLCd28GDlXPmUfa8vS4pJmROeq8EVFl7F/1Sk3/sP+u8W7xpRG7A22Nk8TPkLj5dJeubRrlvoLoozoIj8HAAA=";
            const string previous =
                "H4sIAL/UH2sC/53Wa0hTURwA8Hvm5iPfpmWZaWWlaaYtTAzcvVj2gsqKYkHpyH3KcpRQqMQgBAXTLKNmX+whQT4So5QMvNP0Q0oP" +
                "iZKiYh+yqEBMNKMvef7n3jt3t/9GHRjbzv93Xv977j03/IDxkG7WNPWnZX/ZntCj1fkX20YjzJtPzhaOZ3f//sJPBLffJoRwSiFE" +
                "x3krXsJIyFsLwhEk1Cmy72aRoK2lb41br4E05uxBwrxdqrDLrdUVVlEtOLXg1UJQVfCuFRqOzCS3QZ2jPE0gTbaHzj8d2ydhxISq" +
                "GoHrWT6o/CHq3FQLznw1S7PkeHkEIg/nTAGTqsq5pEiz46APDWOulbToleUT4j35dASiV11GMj/z8kQ5VU6lK+e2SA/Ob+6j9ToN" +
                "jqvvn87VMif2edho87FOcgbP/Skbyp85nvcyLi0BrFGGlG5eRFwgW4vsODviglh/cj9FmFvA+hMlV425YGlRUnwf5kJc52fBXKi0" +
                "XsHHesOk/gQf6w1nTs4zut4INm4z72N+kdKeEXy4KNd1WDG3kF073u4WdnXRzEXYOfWjydXFMCeK8ze4m7MaFtG9Vd+fAvPb4Uj3" +
                "fH9YDYupS6gqhHHvWAZ5xMUyVwGuyabD+ltC3Y+CIoE5owFxS6lrspkE9tzKw/qLoy7VcRnm1VD+BnPLqOvOH4H4WO8kto54GLd4" +
                "GFzO+G474pZTd/b7ADjt0DnMJVCn6ewCF/uqAXOJ1D091gBu6Hod5lZQV2CygLv34QLmVlJXUdIIrmfrfcytou6mMRFcVukY5pKo" +
                "2xV8CfbVx5ZRzK2m7lqgGeJ1mcOYW0PdQG0lxLsmbmBuLXWl0zaIG+IbMZdMnf7bXYhnfT2PuRTqKvdehXhujR5z66gbMz2B+Gt7" +
                "FuZSqRNfjED8XW8Y5tKoO2X+DPHInF99iFtPXWzrJ3BHRh9h+zSdugfbHoOL3oLu5w3U/bzyDNzMwTjs/sigrjjlJTjjrZ2Yy6Ru" +
                "qrYDXEjrYcxtpM7yvAfciexKzNHXgYC34+2wr/wd7wVvh6FS0cmrXgOU2KY8H29/3koxMirxLzOfKTOfhvqkSCUepfyKUX4FwVHM" +
                "jlCtckhqlGNGrtMqT2bdf80VL1bxX1v4u7zP+MGhFC0dJnI6A0pKj5tKcjLn5voXAbFKlfoLAAA=";
            string sample=isV0E?oldest:previous;
            using var compressed=new MemoryStream(Convert.FromBase64String(sample));
            using var gzip=new System.IO.Compression.GZipStream(compressed,System.IO.Compression.CompressionMode.Decompress);
            using(var target=File.Create(path))gzip.CopyTo(target);
            var original=File.ReadAllBytes(path);
            var world=FarmSave.Load(path);
            var ordered=Wire.Decode<FarmLayout>(Wire.Encode(world.Layout));
            ordered.Objects.Reverse();
            var imported=FarmSave.Load(path,ordered);
            Check(imported.Layout==ordered&&FarmObject.Find(imported,imported.DispatchDepot).State is RailwayStation,
                "match imported placements to current scene");
            ordered.Objects[0].Frame.Pos+=Vector3.right;
            try { FarmSave.Load(path,ordered);throw new Exception("accepted modified scene"); }
            catch(InvalidDataException) {}
            Check((isV0E?world.Seed==937&&world.Money==138&&world.Workers.Single().Profile=="tester":world.Seed==193)&&
                world.Objects.Count==world.Layout.Objects.Count&&world.Objects.Exists(o=>o.State is Well),"legacy placement migration");
            Check(File.ReadAllBytes(path).SequenceEqual(original),"legacy unchanged on read");
            FarmSave.Save(world,path);
            Check(File.ReadAllBytes(path+".bak").SequenceEqual(original)&&
                Wire.Encode(FarmSave.Load(path)).SequenceEqual(Wire.Encode(world)),"legacy backup and upgrade");
        }

        static void Upgrade12(string path)
        {
            // Captured in 0.8: one quarter-turned field, a water tower, a mill supply barn and a loaded header.
            const string sample=
                "H4sIAAAAAAACCs2Yf0xVZRjHz3u4kBqBXkMxBYRMQckucfFHkfccbhkwtzTzB6xEy4teYwN/lAmrXYYWOBTnKIaMykRb5cZdWqu14lyMHIxqq1"+
                "xOBsXWghybblot/aPO85z3ns653Ofe42yNs5173vf9ft7ned/3POe57zn2tSXr069fWnKj+vyV4oaKP88WNGWkDJzO3FFWaX+vpLk/vyj1JmNM"+
                "0A+1yFisEOmIIBNSpB5MYITkV7Tr2woje/PrQ8EyEywdjCUIMG3GIhhm4JrXJfipf2pjg9pYXn7KxaCc1Te8BxYrshUxpHFszUsSCCIlQlsMJY"+
                "Jgo0QQYs2rUC/D78nnRtZjo8/FoNzxWnIOjJoZVxl+bXvfSERQcTEot84/WsZBKcDBQBRQsAr6FKsWBasWJasWZYugZAEUw0cAC57hRDEYAYXD"+
                "fnQxXJ2N1037vC1o0bbKU76HSVNmdpkjN/ZJ77btKLiMAkYldC69+Pn77DYHlZs7gPcm7UCDOiinO2RQF0840PfSg7W5qnxOH5QqdHHhDAimQV"+
                "l74gLGxk1th25ip9iV3t3bHWH6qgENUN0nfeeZFft+fj8F5Zbti52qXqw/XpQnSC3L4aqnCMxO+mP3MNT04Mk31R4x1VaYai5TTTLVZFOtwFRz"+
                "Q+3fwHjUWBXYY1jVV3ClsaqlmMNqymHLQjIr42mITsmC0NT9+wpR45SuMHnfCPO0prjC29OTnU07JSmCX4FnQbWTg0eTpBBcnOY7yAkBgruDD4"+
                "LbqaK4SZo9hXP1FDeZ2wtEsTdFsydF4+7k85WjzDeez1eOMt+7uF8pit8Eza8iRZlvIr/HchR7UzV7wazro7hp2lpLgXGymbNr3NSAMcWF4aZr"+
                "nKIYA3Ic53PdDbHQ1J2F4yscXiwL4bkk4NIOlKHfjqoeieBmaFwNcsdaYyl7M4EbW7NZ1rgSF8ElA3esdYusZW83ZW8WcNmJR76Aqlz6G8XdA1"+
                "x6Sj6Of7ZjlOJmA7ex7ivUPy4co+Y7B7jRX0aQq/1oN8WlAOde1IPcrOxJAYJLBe7Tv35ELuGPXIpLA25Vo4JcW2cZxc0Fbmfbu8jtSF1LcenA"+
                "1eRoXFnpKxSXAVzLrjrkPuzwUdy9wFXmv4rcdz93Utw8nK/wLfw1CBeaf6W4+4D74QUbxrNj+iDFzQfuoOdl1Gs9AYpbANzeS/tRf3P/cYrLBK"+
                "6+V9N7BtspLgu4G1caUT+aV0lxC4EbOnsC9dI55PotwrhqPoe66PRSXDZwGeveQv3Fz7Io7n7gjnvPoF5zIY3iFgP3bOIQ6nleG8U9ANwzmz9A"+
                "fYN0SiE4B3DtYh9y35x8h+JygNtX3YvcukOtVD54ELifpC81e0Xt1POWC1y/ZwA5/4bLFOfEdebrsrVrhOLygNv2xGnkfAsyqbyxBLjL13i8L6"+
                "+guKXADay2I9eSNERxy/B+DL6O69a78Hs50iZBb/BLxncgo+Z0s9VQnCtMjGOGm9YaC4y7pDBDhj+vpP9xsBNg1SbIjYvwleMWjq38WhNqPa7Q"+
                "U1Hl2aUH9Lxpuju7XkrSS5Nxm6ptL236BlLUt2C2/2jWX/c/LWmvptWyBTxOXyxmGzcGtYm/MbB4Qf98YvWMF55Xr6Mx1k/db/xtLcHf6saXPR"+
                "6SeTK7jW/isJHks78qGQFDwirirzRVMgEU83eUIxy4GjAs3Pgj6Ci4L3a6zfZEYyIZ3z1qgLAYITncxwX13sbg3t3O99zBh0PcuUX18w9Nx6hr"+
                "rhQAAA==";
            using var compressed=new MemoryStream(Convert.FromBase64String(sample));
            using(var stream=new System.IO.Compression.GZipStream(compressed,System.IO.Compression.CompressionMode.Decompress))
            using(var output=File.Create(path))stream.CopyTo(output);
            var original=File.ReadAllBytes(path);
            var w=FarmSave.Load(path);
            var a=w.Works;
            Check(w.Workers.Single().Pack[ItemId.Hoe]==1&&a.HasTractor&&a.Owns(Implement.Header)&&a.Bin[0]==4,"12 inventory and tractor");
            Check(w.Sites.Count(s=>s.Kind==SiteKind.Plot)==16&&w.Sites.Count(s=>s.Kind==SiteKind.Tilled)==36&&
                w.Sites.Any(s=>s.Kind==SiteKind.Plot&&System.Math.Abs(s.Growth-.363f)<.0001f),"12 growth and prepared soil");
            Check(w.Sites.Single(s=>s.Kind==SiteKind.Sprinkler).Tank==IrrigationTanks.TankCapacity&&
                a.Buildings.Count==2&&a.Buildings.Any(b=>b.Kind==BuildingKind.Barn),"12 devices and buildings");
            Check(File.ReadAllBytes(path).SequenceEqual(original),"12 load is read only");
            FarmSave.Save(w,path);FarmSave.Save(w,path);
            Check(File.ReadAllBytes(path+".pre-12.bak").SequenceEqual(original)&&
                Wire.Encode(FarmSave.Load(path)).SequenceEqual(Wire.Encode(w)),"12 backup and upgrade");
        }

        // Written by the 0x11 game with a pending return trip and domesticated fish.
        static void Upgrade11(string path)
        {
            const string sample =
                "H4sIAAAAAAAACq3XfWwTZRgA8Pft2m0MHNv4GCpa1AKODdbZwUTG7sqs7g+N2yQLaBwzjLFFdJgVHOwPu5h9acji/KLTKNHphBicIUaJ0V4Hii" +
                "xR/1kZzEypREccxixgTIBE73neu9vd1qcr0Uvues/7/O5537u+d9dmPrq1yt4+fnlH5fGssf7xSNPfw6+96vI8vPPElf6n8if+qBi7GuScM2NR" +
                "dzl3sHhLnDSRincEZ5xIDSji85BCCf1Q7/oZVdMZnBanjuRiPaR1wWTYdG7e0qU21tV9IHHYzxmK+uFixK9im9Z4qaJZhoSNSkJbEpWEhJ1KQs" +
                "LBmPmKdXph+/728SpsDEgc9vs6lhTAqLn5KsLW/tzr8xEqEof94IqebRqUwxoMzwJZojCgJFqRJVpRTrSiN0EoJwBtsWcA19dYSZu28rLoAHYR" +
                "3Z+Hn9X7Gt7AivaHdtT5uZyWHbIU5Y7Khp31mJDMCZyVcPBjZ788wv/joDyeHxVocLZ1qYMqLJ02qLPvubHvohdbPWr6hDEoNRHSEscgYRlUYn" +
                "dc2NxY/eaBa3iQ44GGpnp3jGPVCQ3ohc+HTvFE6g9o3ydTbri+rVWNfUyfkeaeks0dqY+We+HTeETA02fqtrsPImPybLBExZZooyUqsUSSJZIt" +
                "kdcSbYJoamKUmkPG78fQuII+c2jDM3w7TW0qmvYUhshOXmexdA/+VWITTgnNYNyCtceaIk13ghgPO7tYZTlOv7A4xEFubTbJCuGSRd+6Y2HCpY" +
                "h6ep1yyqWKeormOik3R9TT+9tNuTRRT57NzRX13NrsJs93nqinO/J8bxJOvPcYq6FcuuhX0VyAcvO1et5Z6mWIevpTl6yXyfBay+EZaavLEi7D" +
                "cLbYboFw+vcmBjvDBaSF6jalezAHx1cWXeNlsd0icM62bdhv3+6vZcItFq4FXW/QQdXLBneposYr3FaJcEvA9QafROdsK6Xq3QzO/kMNjuv05D" +
                "nK3QJucW0B5k/yCOVuBbf+lUHMt3x8nTrfpeA+8w2j2xtZFfv7DUi3gSvpFvVyt/godzueh3QE3fPVFZRzgvN8/wW6lEc6KLcM0nx5H7rTkf2U" +
                "uwPcN87D6DKP9VDuTnDRzS+hC711gHJ3gctuD6IrHn2Hci5wBVUd6FqvH6bccnAX8o/LED647hzlVoDb920bzifbvAuUWwnu6ohLgbAv7zfK3Q" +
                "0u6bIL856PhimXA26vX9zfzeePUm4VuOiyPZgf295NuVxwgV97MZ/c/DLl8sAxxyeYf+JgF+VWg7vmfFfcl0OPU24NuJ7yk5h/9rsiyuWDu/hM" +
                "P+afdqdTzg0u4g1j/tOLqZQrADc6+TPmf885oxDuHnBfTfyCbmTtmRDhPOBWHv0JXe75dJlwheDKKsX5tvw5Srm14P4Z/RDd5J4rlFsHzld8Ct" +
                "3GkQ3U86UI3NKJRjzPhe3DUy5pOjYdPaB1a/yNM3KFpbhH/7m8gaU2xogxdpQ37Gr0GylXpkGyjL1Fxt4c/PEAS5rx02qu8b7KMNrsxrvJ8X+M" +
                "3rTo/8fiLvpPXc6T8C0Mb9gFRhvjqY27alfXNzb51bH9Cx25HZ5eEAAA";
            using var compressed=new MemoryStream(Convert.FromBase64String(sample));
            using var gzip=new System.IO.Compression.GZipStream(compressed,System.IO.Compression.CompressionMode.Decompress);
            using(var output=File.Create(path))gzip.CopyTo(output);
            var original=File.ReadAllBytes(path);
            var w=FarmSave.Load(path);
            Check(w.Seed==2718&&w.Money==129&&w.Orders==1&&w.Dispatch==8&&w.Tamed==3&&w.Nursery.Roe==6&&
                w.Workers.Single().Profile=="old-host"&&w.Workers[0].Name=="Pilot","11 crew and cargo");
            Check(w.Trade.Used==0&&w.Trade.Dwell==GameRules.Current.Harvest.StopSeconds&&w.Trade.Level==0&&
                w.Works.Buildings.Count==0&&w.Works.Grants==0,"11 homestead and neutral exchange");
            FarmSave.Save(w,path);
            Check(File.ReadAllBytes(path+".bak").SequenceEqual(original)&&
                Wire.Encode(FarmSave.Load(path)).SequenceEqual(Wire.Encode(w)),"11 backup and upgrade");
            FarmSave.Save(w,path);
            Check(File.ReadAllBytes(path+".pre-11.bak").SequenceEqual(original)&&
                !File.ReadAllBytes(path+".bak").SequenceEqual(original),"11 original survives subsequent autosaves");
        }

        static void Upgrade10(string path)
        {
            // Captured with the last writer before Route 17, with two workers.
            const string sample=
                "H4sIAAAAAAACCt3Yf1AUVRwA8H3Hnr+K4yQNIZAkk06IDkFRSneXQ7k/wEIbB/kDsQBhxgrjKJPGKKKEuRtnsmzQP6KRhPEPo9GJtIi9Syez/m" +
                "CyZgwtu/5xppFJp2yamrL7ft/eugv3vduyv7qZu92338/7vrdv377bO+fGzZuqHT+68gtbF56omjyeMSmm7bSVf1F3feSJo3ldWb63vz3EGBP0" +
                "F2N2Id4rTpgIxavBBEaEhlW+7VcZWVvbPjQtq0OAc2IsTkUGqbWyDB97Hq3piRxsajosMdh3nQ37YDDiZ7FNOXileqcMARsVhGNJVBACIhWEgN" +
                "1w2tBnBT7fefzyJjzYKTHYH3h1QSH0mhlHET7FZ/enIFQlBvt9S17bokE5qMFgAihYhZ2q1YyC1Yyy1YyKRShbgLbYM4BF37GCtugM8IaHsYnw" +
                "rnzc1j3X8iZmFCsbm3xMnpM2Zp659g0t25oxIBkDOCuhcu350SPsFjtVVHQBr012d0+kU8WeKZ06f8iNbZf0vlgUCX+idyoSGNMCxyBg6pS1Oy" +
                "5oPFh3MPAHVrKva2lrdseoG5nQgLo+OPsps5J/WLuegvqP8+Md59VvL6olWFoehK2+RMDqc/O2Ww0lffKsMZUkU0k2lRRTqcxU8phK5abSWijd" +
                "nBjrjEWBVWBRH0GvsciXmCNwqHTKKsy0ZYhecgVhb+j6Ght36liMdd2ItWVNlWLn0xc7kb9lOU67grYKRiq5tdkkq4SbwduOOiFIuJk8XzRPK+" +
                "Vm8Xyq5vZQbjbP59Tij1Bujrl/ZLu3aeerJDjf27V8SoLzTdauiZygXQdvV03kUrR8SgLn1MY5kZvLx1oOTgubXSp3zqBxiYvh7uBOVY0Tcprr" +
                "lObBXNgbcmH/vOECRYjt5oPL7t6C7Q60npYJdyd3HegO9NmpfGngrlTXK9xtlgi3ANyBvq0KX709VL50cC83VmK/fJkTlMsAl5JzEl27/yLl7g" +
                "InrkzG+PKhbyiXCU45+BHGt177ixqXLHAd/jC65MA5yi0E55RG0LXudgUJlw2uvjuE7nTBRsrdDS6zdxBd76wGyi0C9/GOfn6ey/yUy0HXtBtd" +
                "6MYuyt0DLreG5xs/M0S5xeDGn/ej+zU0QLl7wa2frENXVfUh5ZaAW919Fcc3r+N7yuWCa8/Zh87x2CXK3Qcu8PMxnJ9LCyYo5wKXV1bG77cNX1" +
                "JuKbhra7sw/nThKOXywP3200sY/zwrQLl8cPOefB3jlxd1Uu5+cL/sG8H4pZkvUK4A3ImMPozXniqh3APgJtNPYvxiWSXl3OBavIcxnn/VQblC" +
                "cOWhzzB+9Idkyi0D910tv66lHhd1HxWBG93P3Rtfv0+5YnC/q3x+rsqdoNxycBcGz6Ebt6dT68EKcBW1b6FreyWNciXgtgfOoPO76ym3EtzxP9" +
                "9D9+7gM5RbBW5H/wp064e+olwpuMYbp3Ce9tQYXIwvEf3AsGz8TWWMFXsE/uONCbf8aiA6wZIe3t6gBxbP1UGqvjdf35uNjyz8UUPUHyZs+tex" +
                "qD94JemPVv9B342DrFpAM6gB//fDZpv2J0RFe2Ob7/86cCwJH5pStYed6DQUm59q8zH7Njj1SPf+Bk4ohXsNEgAA";
            using var compressed=new MemoryStream(Convert.FromBase64String(sample));
            using var gzip=new System.IO.Compression.GZipStream(compressed,System.IO.Compression.CompressionMode.Decompress);
            using(var output=File.Create(path))gzip.CopyTo(output);
            var original=File.ReadAllBytes(path);
            var w=FarmSave.Load(path);
            Check(w.Seed==170&&w.Workers.Count==2&&w.Workers[1].Profile=="guest"&&w.BusRuns.Count==0,"10 default bus state");
            FarmSave.Save(w,path);
            Check(File.ReadAllBytes(path+".bak").SequenceEqual(original)&&
                Wire.Encode(FarmSave.Load(path)).SequenceEqual(Wire.Encode(w)),"10 backup and upgrade");
        }

        // Unmodified 0.9.0 review save, including the tractor, paid header and a barn.
        static void Upgrade13(string path)
        {
            const string data=
                "H4sIAAAAAAACCu2Ze1wU1xXH5y67LIsvngI+eIkCghEFi8bHDs9oTAyouwFUlCjLI01FISramDWIii010WwCPlGR+IgVP0SlPuoiQVPU" +
                "CtSg1TRBIz4apGKqHz/VT9o9Z3aH3WUPkL/aPzqfD8zM/r5z7j3nnnNn5o7rrGT1k63NQd7nV62dGBb81uop23e/PWSEbnCoJOj98rvl" +
                "r8vknzHGOHEzHDIm47rbbMiS7iXCIEqMY0Q7lXphX6ZnZFeM+/dNx4zr1cZYf8OfhEPPeUePs9ZGmdA1FJXWfcZ+T71VGQU/3FoZivvU" +
                "/KxP0aL0tXRNHutilMlmZmVkomBhUKOpUDK4OOX6mYOGoVBw4nBIQuSTu3TMzEODHa3eKpgWIm86sesU8QqLHkjNRN6vsslClJmLtU++" +
                "Ui6ZXC86Zm9DFK+Wm4vQ5txNY8XeOtgQxd4qBF/Lasw7krqt+DkkC5PFZ+VmhtkYaK0hjgaooLr+AhMH9/reMOxR5MY14V0G1yCeNYpV" +
                "FoMbHn4Tu+pTWGQY3IgYq8G1NBpRKw6upcGIWovBxTaZeV5j9Jd/MgCd0SsZHJeO2DyfoaOiY2VKG+lZZoolhm3D7KQiZkwmOA6uv5UH" +
                "dSxaeRo0t6sV8DUi/Mez5TmTlS0r/6lsS1zBM1MM4N/M6p+U5qLElEuCaF9jLtqZcgnEtsRYC1FqyqXOLmzAutm38J6aGYcPjsvXe475" +
                "uVWg57upAr3eRhXgFVQV6PXdVIFeb53o9tZijlmJyM1FIdGX8jaqQBT1VlUgzDJA/OwqkBgTjjcWklBQthNOiGtvQdO007NFrrcW+d5a" +
                "jOolyPcILjb8UCTmJCPuHXCrWAn7zkl6FZ6Kc82vzVWOvQenYmdWw5lYknijEtNca25HwtZYXPiBxVmBxdlai7NCi7N1Fmfrzc/Qn8OG" +
                "MmArrO6UxqoPMyYAr+9yi+2sL7tOjqshODsja7STQ3FSgTXVqJbiZEZ7NT3YsxfsmTKetCc3+hvVg78ORn+jevBXYfTZmMUJFOcotGua" +
                "sEg/+gj2nKJ6sNdXsGfKddJeP8EXvqaLbMn1FzinGusnOytugMBZzq1dOK3SCWK99Goz2su+X8Zztjln4MIfNCI34FJIDcG5ALfu8CXU" +
                "B91mFOcKXE62wOn6uEURnBtwksFnkNtSMZqy5w5c4IY/oD7B4wrlx0Dg+qUdR+57/4lUux7AFTQeQ27X+N9Q7XoC9+3OfaiH1MyiOC/g" +
                "HB7tQF2fv57iBgHnqNmGeuQrARQ3GDjFhSLU0/3WUdwQ4HwKV6G+tVRG+TtU4OYjV55TR8XPG7hN54LRztRbL1H2fIBrS1wQJbSbrCQ4" +
                "X+C2lqZFCU9zMZQ9P+Di3T5GvY7bQ/nrj3latRM59eQ1FDcMuITG/ci1fB1IcQHANbYK3Imn96m4DAfOo7UKOc+BmZS9EcBF5l5B7oJX" +
                "E2UvEOMc14pcRjvpbxDm38hm5E5+dpHigoH7Sm8XDaftc05S3Ei0N+0B2lvrfYbiQoCrOxZ6Dk7DOoZQ4xYKXK1zAHKf3tVQ3CjgfjgQ" +
                "jJzm+DwqLi8BN2yQP3KjD3ZQ3GjgNk4aiv6yImFvgwsDbvnzQNR/9yiE4sYAV1jSB/XW1iCKGwtci8QPdfkuB4qDdx156r+FeXzvjEXn" +
                "CC4C5w3X6cgl5SZT3Djg7BsuI3d6jz3V7i+AW1Bdh1xqmifFRQI37XYbcrd95BQ3HrijsqPItQdJKG4CcH36DkJ9YdyHVF69DFzJxiHI" +
                "7Us9QnETsT7y+yO3JZyst0nAJRULcTv1/X6KgzcYeXNhLHK/fbeU4qYA92a58ND/44wxlL9KHN+K08i5/sWf4iB/5T/5liC3ong0xYEu" +
                "H6oSljI+b3Ki8gCul+9RZAlLHtnPKT9igNM1PcT6iX3hTNmLBe7yeQ3qQfOXUvUbh/OGx0LkMk56UFw8cAHbVMj9URtEca8A5/TsZYxH" +
                "y2wHipsK3KS86ci919yP4qZh3udewXhUSlwpf18Fbv+RDuTC1P0objpwLkf/hZxDqg/FvQacf8t32C/5znvUeLyOeR/NoR+n3RspbgbG" +
                "b8cztOf4ZRvFvQFcdUsk9svtb1l6gksA7uapQOR2pldTXCJwU8ZsxXYb7zlTeToTuLEZu5Ab5OJNcbOBa0//B7anTvGm4qcCrvXaLfTz" +
                "cqQXZU8N3Am5Hdo5ciyU4t4E7tWrNWjvxJwRFJcE3PG68Wiv5U9kHiQDdz5CmDeWaeQUlwLcVZcJqEvSGMXNAW7J4MFCnY8h70dzcf57" +
                "noHc9pDJFDcPuKah7VjncQPJeSgV6+PiMbRX6/QDlVfwiiovv1+H3PJ7UsqPBcBlqoS8n64k/U0D7oaX8Hy19hjJvQVcxySJ8BxRFUrV" +
                "+ULgHikeYv+/q0yiuEXAzagVxisl+a/Uc0Q6cBfSZ2HcpPXfUvY0wD05NBO5kpJnFJcBnHdpHHIJD+2o8cjE+i0Q1kY0zW5UXLKAC1ks" +
                "vE/MOiChuGzg7u4R3j90m0ZR3Nt4P9/1AuvyRpEL1b9fAnfS9RByrhP7Utw7eP/okAnjcYqjuF8B9+fWE2gvfiCZ94uBc//GB3VH/TUq" +
                "T3OAGx4zDrmbd+opbgnm303h+a/jzmOKW4rzwSqhXf1jjopfLsblsQPq86btoubTPHzv/lKG3MhUL6rdd/H91/sDzKd6+SgqLsuAY8Wl" +
                "mMfZ24dQ/VsOnCrWF/V3XpD5twLzb8JA5M4N+4bK53zM+ywFcn/f3K/THhdfKo1htj8IVfLmK+zmWkQMg1sS8+X+F7brlx5HU5q2ZHi0" +
                "xZL3f7/L/+9C59e8zjyV9vaaLr8swoeT9UprhTk1fNSobahuqGqobPiiobpRK14f4CzacRGP3MUjb/FIgUuXwpKjVFxUNK3mOYm/ScWV" +
                "O1lvP552sz0NauMPN++dZF16xGaP/w01yZi0mxgXGReATVvn7MNsBf+RsfpNi5gRMTIrAz0NjPFbsnjTruR4lWaB+mqFlypFw7EUVedV" +
                "Wi7pk22zL9pz43WJijtfp8cWq9XJaQrdtkOG5zCWULbBbZmuQuel0TnmGxyCx0iJzNMtVlLeyBQK9/LMLx7scPfNk0U12fvpmITjee2W" +
                "BL4sMfvGNQ/31VnXddoPE12cE+0LXAIkASpDawpOW7D5ZEbpyKwRXgHjtFzZAl9OXarlDhrekIbt5jheF82pMyScqhm+EsFXFY/k4W7a" +
                "hN3Zhalxd5NV54Zv/pjfHPeRVmFKBkiudBVv+FPxKb8vlaYf6MPJepPPdra/6BuatcP15v7GdWLTYEozF+fmGcL2H/9Ic5KUIAAA";
            using var compressed=new MemoryStream(Convert.FromBase64String(data));
            using var gzip=new System.IO.Compression.GZipStream(compressed,System.IO.Compression.CompressionMode.Decompress);
            using var output=new MemoryStream();
            gzip.CopyTo(output);
            var bytes=output.ToArray();
            File.WriteAllBytes(path,bytes);
            var w=FarmSave.Load(path);
            var a=w.Works;
            Check(a.HasTractor&&a.Owns(Implement.Header)&&a.Tool==Implement.Header&&!a.HasCart&&
                !a.Owns(Implement.Plough)&&a.Buildings.Single().Kind==BuildingKind.Barn,"13 paid equipment");
            Check(File.ReadAllBytes(path).SequenceEqual(bytes),"13 open read only");
            FarmSave.Save(w,path);
            var loaded=FarmSave.Load(path);
            Check(File.ReadAllBytes(path).Length==bytes.Length+(sizeof(short)+sizeof(byte)+sizeof(float))*w.Workers.Count+4*sizeof(float)+sizeof(int)+3*(sizeof(bool)+sizeof(ushort))
                +sizeof(int)+sizeof(bool)+sizeof(ulong)+sizeof(uint)+2*sizeof(int)*w.Beasts.Count&&
                Wire.Encode(loaded).SequenceEqual(Wire.Encode(w))&&
                loaded.Workers.Select(p=>p.Profile).SequenceEqual(w.Workers.Select(p=>p.Profile)),"13 world and inventory preserved");
            a.Equipment|=FarmWorks.PloughKey;
            a.Tool=Implement.Plough;
            FarmSave.Save(w,path);
            Check(File.ReadAllBytes(path+".pre-13.bak").SequenceEqual(bytes)&&
                FarmSave.Load(path).Works.Tool==Implement.Plough,"13 backup and plough upgrade");
        }

        static void Upgrade14(string path)
        {
            const string data=
                "H4sIAAAAAAACCu2ZeVxU1xXH3xtmYVDZEXABRBQQjSAYXDMzAq6pAXUI44JQZVg0FQX3JhlFVGypUTNRJAIxaNTUj/gxKnWpMxBiirEC" +
                "MWg0jbgQtVEjpklt9ZN2zrkzj3nAAfJX80fnwzDvvt/3nXvPuefct3nO1CWWNGkLmu4HHl4U66z7PNJr+fBBi7688M9B66N2/Itf43jZ" +
                "i+d5TvhYNnlexnX26UQmpM6O4Dm+096+kxea2xA9J9i2XKy/b7KRc13YsuvV2fKVcOi52sn7nEi0fa2iyl6UWL/85JsVGthxc81Q/E1e" +
                "nbkTLUpfTtPn8u2M8rIZmekZKIgM6vX7VTwcPPvq2UOWqVBywnRIwhTj2w3MzkOLHYPJfmBtRbWt4dAq4hGiEUjtRPWAigaRKLMXq3/4" +
                "VLV0fK3gmLwDUThaYS9Cn3O3jhBG69iBKIxWyXwtM9sPJLm48BkkCy+bmJmTEd7BRBsscbRAeZW153lhcq++H44jit6yLrLd5FrEc1bx" +
                "mGhyIyOv41D98wsskxsV02ZyxUajqoXJFRuMqhZNLvZp+auwRqEMf6Ur33FBZ0wqHraLBm+fz6OjgmNlqg7Ss8wWSwzb5llJBbw1mWA7" +
                "tPZmLtSxYOXHkLntrYCvUZHfnyvPHq9qWvMP1YOEVWreFgP4N6PyJ5W9KLHlEhPlZnvRwZZLID5IiBWJUlsutQ5hM9bNvgV3E3nr9MF2" +
                "+SafiJ9bBSZ1J1VgMnVQBXgEVQUmUydVYDK1TXR5WzHbrkQU9iJL9GXqDqpAEE1tqoCtMkD87CqQWBNObS0kVlAdJxyLa3dB27LTtUWu" +
                "uxbV3bWo6Sao7hLEJBRykifOHXCqWAO/rYv0WmwKa81v7VWOfx2awmDegJZQkniiEtLcYG9Hwq8THbhe1MoTtTaIWvmi1kZRa5N9C/05" +
                "bCkDfnWbM6W16sOtCaA2iRTx6c+hlePMBOdgZa12silOylhbjRooTma1Z+7CnpzZs2U8aU9h9VfThb+OVn81XfirtPpszeJ4inNi/doW" +
                "LNKPHsyeq6YLez2ZPVuuk/Z6MV/U5naymHNmnKvZfsI74FwYJ15b23EGlSvEetnlRrSXda9MzXXMuQEXeb8eOZfPwswE5w7cxsOfod7n" +
                "Fk9xHsBlZzHO2MNTQ3CewEn6nkVux/7hlD0v4II3/wn10d6XKD96A9cr9QRytwPHUv16A5dXfxy50lG/o/r1Ae7rkn2oh5lnUpwvcI6P" +
                "96BuWr2J4voA56QvRj16UhDF9QVOeb4A9bQBGymuH3D++WtR310ko/ztz7j5yJVn11Dx8wNua1Uo2pl88wXKnj9wDxJSNKxfnYrgAoDb" +
                "XZSqYVdzMZS9AcBN9Hwb9RpuL+VvIObpsRLkEsevo7iBwMXXH0Cu6YtgigsCrr6ZcSd/vEfFZRBw3s3HkPPpnUHZGwxcdM4l5M77NlD2" +
                "gjHOcc3IpT8i/Q3B/BvSiNypDy5QXChwn5oc8M7s0ZxTFDcE7U25j/Y2+J2luDDgao4PrYJmeEs/at6GAlftFoTczm/0FDcMuG8PhiKn" +
                "PzGPissLwA3sE4jc8EMtFDccuC3j+qO/fEH/CQQXDtzKZ8Go/+FxGMVFAJe/qwfqzc0hFDcCuCbJANQVpY4UB/c6iuT/sHX8/ekLqwgu" +
                "CtcNj2nIJeXoKG4kcPK6i8id2Sun+n0RuJTKGuSSU30oLhq4KbceIHfLX0Fxo4A7KjuK3KMQCcWNBq5Hzz6oL4h7i8qrMcDt2tIPuX3J" +
                "RyhuLNbHamfkdkSS9TYOuKRCFrfTtw9QHNzBKBrzY5H7/fIiinsJuFfL2UX/99MjKH9VOL/7zyDn8XkgxUH+Kn4K2IXcqsLhFAe6or+W" +
                "Pcr4Y4MrlQdwvGKvMpM98sh6RvkRA5yx4SHWT+xzN8peLHAXP9GjHjJ/GVW/cbhueC9ALv2UN8VNBC6oWIvcnw0hFDcJONenYzAeTbMc" +
                "KW4ycONypyH3emMvipuCeZ9zCeNRIfGg/J0K3IEjLciFJ/aiuGnAuR/9N3KOyf4U9zJwgU03cFyKkrvUfPwK834Ch36c8aqnuOkYvz1P" +
                "0Z7Txw8o7hXgKpuicVyef8s0EVw8cNdPByNXklZJcQnAvRSxG/utv+tG5ekM4EaklyLXx92P4mbiehWYh/1tud2Xit8s4B6lfYdc4mw/" +
                "itMC13zlJsbjYrQv1W8icCcVDmjnyPGhFPcqcFMvm9HeyTmDKS4JuBM1o9Be01/IfNEB90kUW19W6BUUNxu4y+6jUZek8hQ3B7ilffuy" +
                "9SCCPG/NxXXyWTpy74aNp7h5wDX0f4TrQVxvcr1Kxjq6cBztVbt+S+Uf3Moqyu/VILfyrpTyIwW4DC2rj2kq0t9U4K75suuwDcdJ7tfA" +
                "tYyTsOuNY0Op9WABcI+VD3H8NyqSKG4hcNOr2XzN1n1JXW+kAXc+bSbGTVr7NWVPD9wPH85AbteupxSXDpxfURxy8Q8dqPnIwDrPY89Q" +
                "9I2eVFwygQtbwu47Zh6UUFwWcN/sZfcpxq3DKG4RnvdLn2NdXitwp8a3GLhTHh8i5zG2J8W9hueZFhmbj9Mcxf0GuL82n0R7E3uTeb8E" +
                "OK+v/FF3Ml2h8jQbuEExI5G7fqeW4pZi/l1n14ktd55Q3DJcD9ayfk1POCp+ORiXJ46oz5tSSq27uXh//rEMuSHJvlS/y/E+2W895lOt" +
                "YhgVlxXA8YVFmMdZ7/ajxrcSOG1sAOqvPSfzbxXm3+jeyFUN/IrK59WY95lK5P6+vVerPe7eSueYdo/2xDuemttr7HVSAPdL+Ox0uTGB" +
                "0ua9+FwjGv3/fsj/H4L9201HazIpuvl6sj2zkFB417pt9Ya6yrpjdRV1H9VV1htsb7e4IDeBdhe2vIQtP2FLiY842aNJqfDw0fbUz1XY" +
                "JxWe8Mm6+5K1Wx9x6REfuRBOXtpRvCx7peTBPavYeKNiJBiD7sfdul84J1dwaq0+JfHyfl+tTs/xOm3rUQYu6Z3ihRfknI8xdeqdL9Im" +
                "FSbqdalKY3Gx5TKLj39rs+cK4z6jr97otMaSE3CVKJH5eMZKyut5pZNXedJH9/eMDMiVaRrkA4y8hFOrDdtS1GUJWdeueHu9kXnVaCib" +
                "4e6WIM9zD5IEaS29KTlD3vZT6UWhmYNDg0YauLKUAE570MAdstwoDXyP49RGDadNl3DaRnhZBC9XvHSDggzx72XlJ8c16tKqvLa/rd4e" +
                "t82gtM01vItI06otX61aV1IkTTvYg5MRARWFx6E9IWGT5YCPnZ3t3tNDPUgzluTkCi84f7mJyisXL1mQunhMdFTEfwFwyjHYRiEAAA==";
            using var compressed=new MemoryStream(Convert.FromBase64String(data));
            using var gzip=new System.IO.Compression.GZipStream(compressed,System.IO.Compression.CompressionMode.Decompress);
            using var output=new MemoryStream();
            gzip.CopyTo(output);
            var bytes=output.ToArray();
            File.WriteAllBytes(path,bytes);
            var w=FarmSave.Load(path);
            byte[] photo={9,7,6};
            FarmSave.WritePhoto(path,bytes.Skip(4).Take(32).ToArray(),photo);
            Check(FarmSave.ReadPhoto(path)?.SequenceEqual(photo)==true,"14 preview");
            Check(w.Workers.Single().Steering==0&&w.Works.HasTractor&&w.Works.Tool==Implement.Header&&
                File.ReadAllBytes(path).SequenceEqual(bytes),"14 steering defaults on read");
            FarmSave.Save(w,path);
            var loaded=FarmSave.Load(path);
            Check(File.ReadAllBytes(path+".pre-14.bak").SequenceEqual(bytes)&&
                Wire.Encode(loaded).SequenceEqual(Wire.Encode(w))&&loaded.Workers.Single().Profile==w.Workers.Single().Profile,
                "14 backup and round trip");
        }

        static void Upgrade15(string path)
        {
            const string data=
                "H4sIAAAAAAACCu2ZeVxTVxbH3wsJIbixCogCIhUQrSBYXJtEwLXjABpKXBAGCcvYEYW61jYWUXCGWm1TRVSoRaq2/YilKuNSEyi1xToC" +
                "Y2OndlpcqDpVR+y0Hz+j007OuckjDzhA/5r+MfkQ8u77fd+595x7zn2b5zxtkut0s3nl6Z3vf/j+QpfisrwNRdu2lTz1Qm6jOfZ27M//" +
                "uXWD53lO+Fg2eV7G9fTpQSakno7gOb7H3mJ8XzF1IvpPs20Nsv6+xEbO9WLLrteBlq+EQ89Vzl5nRaLtaxWV9qLE+uVnXq1Ww46r60bj" +
                "b8ra7J1oUfpMhi6f72KUlyVmZ2ahIDKo01UpeTh4wRdnDlumQsEJ0yEJk0/tMjA7Dy129Eb7gXUWVbaGQ4eIR4hGILUTVcOrW0SizF6s" +
                "/+ET5YqpjYJjjt2IwtFyexH6XLRtnDBap25EYbQK5muFyX4gKWUljyBZeNn07Lys8G4mWm+JowUqqG08xwuT+8Vb4Tii6K0bI7tMrkU8" +
                "axVrRJMbGXkFh+pfWGyZ3KiYTpMrNhpVL0yu2GBUvWhysU/LX7U1ChX4K139xiB0xqjkYbt05I4lPDoqOFah7CY9K2yxxLAVzU8u5q3J" +
                "BNuhjVfzoY4FKz+GLOpqBXyNivz+bGXuVGXrun8p7ySsUfG2GMC/xNqflPaixJZLTHQ02YsOtlwC8U5CrEiU2nKpYwhFWDcH0m8m8dbp" +
                "g+3KLd4Rv7QKjKoeqsBo7KYK8AiqCozGHqrAaOyc6I6dxVy7EpHbiyzRV6q6qQJBNHaqArbKAPGLq0BiTTiVtZBYQXWfcCyufQVty07v" +
                "Frm+WlT11aK6j6CqVxCTUMhJnjh3wKliHfx2LNLrsSmsNS/Yqxy/AZrCYF6EllCSeKIS0lxvb0fCbxQd+LKoVSBqbRK1CkWtzaLWFvsW" +
                "+vOepQz4tZ3OlNaqD7cmgMooUsSnP4cOjjMRnIOVtdrJpTgpY201qqc4mdWeqRd7jsyeLeNJe3Krv+pe/HWy+qvuxV+F1WdrFsdTnDPr" +
                "17ZgkX70Y/Zc1L3Y68/s2XKdtDeA+aIydZHF3EDGuZjsJ7wbbhDjxGtrF06vdIFYr7xkRns5typUXPecK3CRt5uRG/RZmIng3IDb/N5n" +
                "qA+5xlOcO3C5OYwz9PNQE5wHcBLfM8i9VjWWsucJXHDRn1Gf6HWR8mMwcAPSjiN3PXAy1a8XcAXNx5Arn/BHql9v4L7edwD1MNM8ivMB" +
                "zun+XtSNa7dQ3BDgnHVlqEfPCKI4X+AU54pRzxi+meKGAudfuB713aUyyt9hjFuCXGVuAxU/P+C21YWinZlXn6Ts+QN3JyFVzfrVKgku" +
                "ALjdpWlqdjUXQ9kbDtx0j9dRb+D2U/4GYp7W7EMuaepGihsBXHzzQeRaPw+muCDgmtsYd+LHW1RcngDOq60GOe/BWZS9kcBF511E7pxP" +
                "C2UvGOMc14Zc5j3S3xDMv1Fm5E6+fZ7iQoH7xOiAd2b3Fp6kuFFob9ZttLfJ7wzFhQHXcGx0HTTD24dS8zYauHrXIOR2fqujuDHAfXco" +
                "FDnd8cVUXJ4EbsSQQOTGHm6nuLHAbZ0yDP3li4dNI7hw4FY/Ckb9lfthFBcBXOGufqi3tYVQ3DjgWiXDUZeXO1Ec3OvIU35m6/hbc5fW" +
                "EVwUrhvuc5BLztNS3HjgHJsuIHd6vyPV71PApdY2IJeS5k1x0cDNunYHuWv+coqbANxR2VHk7oVIKG4icP36D0E9Pe5VKq8mAbdr61Dk" +
                "DqQcobjJWB9rByL3WiRZb1OASy5hcTt1/SDFwR2M3FwYi9yfni+luKeBe7aSXfR/PzeC8leJ81t1Gjn3vwZSHOSv/KeAXcitKRlLcaDL" +
                "h2nYo4x3W1yoPIDj5fsV2eyRR84jyo8Y4Awtd7F+Yh+7UvZigbvwsQ71kCUrqfqNw3XDKx25zJNeFDcduKAyDXIf6kMobgZwLg8nYTxa" +
                "5ztR3EzgpuTPQW6DeQDFzcK8z7uI8aiWuFP+zgbu4JF25MKTBlDcHODcjv4bOacUf4p7BrjA1m9wXPJ9N6n5+A3m/TQO/Tjt2UxxczF+" +
                "ex+iPeeP7lDcb4GrbY3GcXn8PdtIcPHAXTkVjNy+jFqKSwDu6Yjd2G/zTVcqTxOBG5dZjtwQNz+Km4frVWAB9rf1ui8Vv/nA3cv4J3JJ" +
                "C/woTgNc2+WrGI8L0T5Uv0nAnZA7oJ0jx0ZT3LPAzb5kQnsnFo6kuGTgjjdMQHutn5L5ogXu4yi2vqzSySluAXCX3CaiLknjKW4hcCt8" +
                "fdl6EEGetxbhOvkoE7k9YVMpbjFwLcPu4XoQN5hcr1Kwjs4fQ3v1Lt9R+Qe3svLKWw3Irb4ppfxIBS5Lw+pjjpL0Nw24L33YddimYyT3" +
                "O+Dap0jY9UbNaGo9SAfuvuIujv+b6mSKWwrc3Ho2Xwu0f6OuNzKAO5cxD+MmbfyasqcD7od3EpHbteshxWUC51cah1z8XQdqPrKwzgvY" +
                "MxSd2YOKSzZwYcvZfce8QxKKywHu2/3sPsWwbQzF/R7P++WPsS6/LHajxrcMuJPu7yDnPrk/xT2H55l2GZuPUxzF/QG4v7SdQHvTB5N5" +
                "vxw4z6/8UXc2XqbyNBe4J2LGI3flRiPFrcD8u8KuE9tvPKC4lbgerGf9Gh9wVPzyMC4PnFBfPKucWnfz8f78Ixlyo1J8qH6fx/tkv5cx" +
                "nxrlY6i4rAKOLynFPM7ZM5Qa32rgNLEBqD/3mMy/NZh/EwcjVzfiKyqf12LeZyuQ+8eOAR32uDlhPjFdHu2Jdzw0ddXY66QA7tfwST/0" +
                "6TRK0+ypUotG/78f8v+HYP9208maTPI+vp7syiwlFN6laXuzvqm2qaapuumDptpmve3tFhfkKtBuwpansOUnbCnwESd7NCkVHj7anvq5" +
                "CPukwhM+WV9fsvbpIy498uMoBJSXdhcxy14peXD/OjbiqBgJRqHvkbfuF87K1ZxKo0tNulTlqdHqOF6r6ThKzyW/sXPpeUfO25A2+8bn" +
                "GTNKknTaNIWhrMxyocXHv1rkscpwwOCjMzivsmQFXCdKZN4esZKDzbzC2bMy+YPbe8cH5MvULY7DDbyEU6n021NVFQk55su+ni9mXzLo" +
                "KxLdXBMcC9yCJEEaS28KTl+w42RmaWj2yNCg8XquIjWA0x7Sc4ctt0oj3uQ4lUHNaTIlnMYMr4vg9YqnNjRIH/9mTmFKnFmbUee543XV" +
                "jrjteoVttuFtRIZGZflqVJp9BmnGoX6cjAioKDwOXQkJmywHfPA80O5NPVSENGt5Xr7wivPXm6q8Ytny9LRlk6KjIv4LH8f6lkghAAA=";
            using var compressed=new MemoryStream(Convert.FromBase64String(data));
            using var gzip=new System.IO.Compression.GZipStream(compressed,System.IO.Compression.CompressionMode.Decompress);
            using var output=new MemoryStream();
            gzip.CopyTo(output);
            var bytes=output.ToArray();
            File.WriteAllBytes(path,bytes);
            var w=FarmSave.Load(path);
            byte[] photo={9,7,6};
            FarmSave.WritePhoto(path,bytes.Skip(4).Take(32).ToArray(),photo);
            Check(FarmSave.ReadPhoto(path)?.SequenceEqual(photo)==true,"15 preview");
            Check(w.Horns.Count==0&&w.Trails.Count==0&&w.Nudges==0&&w.Works.HasTractor&&w.Works.Tool==Implement.Header&&
                File.ReadAllBytes(path).SequenceEqual(bytes),"15 steering defaults on read");
            FarmSave.Save(w,path);
            var loaded=FarmSave.Load(path);
            Check(File.ReadAllBytes(path+".pre-15.bak").SequenceEqual(bytes)&&
                Wire.Encode(loaded).SequenceEqual(Wire.Encode(w))&&loaded.Workers.Single().Profile==w.Workers.Single().Profile,
                "15 backup and round trip");
        }

        // Last release's test slot created during an isolated arrival.
        static void Upgrade18(string path)
        {
            const string sample=
                "H4sIAAAAAAACCu2ZeVAUVx7Hu4cZhkFUQI4RBZUQPFC8MOA5PSKnGhFhEIJcCoJGASFR1LijgIC7RDxQMR5oAA9iFaJGTMo4YIyWOYBsXI1XPMpr10qsRUkq"+
                "m012fr+eabthfoB/7f6xXQXTPd9P/957v+O9N93qebG6IKU+IXHw4MhH9XnzP1yodv/50wV/ufrH/cxynUe/aTNuLWdZlhEO4zlr/41cgxfF8AWe6YuaGNEh"+
                "EMJdCqarowuZkLq6g2VYQqoz8J+VBpa82/T5J/M520W3Ozbcx/gnY9BfnK3ruY4sy/cORYl/ZKY/NvRunRa+uLt6JH4m5GXsRIvyWalpuWwno6wiMmNxOgoS"+
                "g2lpNRoWbo67dvaoMYAqRgiizEc5tVPHRCMx2tEbxB3rKHLmC6uXIt4h6YFcJHJD6r6ViAqxeP7FJU321MvCwKwtiMLdSrEIbcZvHif01saCKPRWxY+1slHc"+
                "kYQPSv8F+cIqgjNy0sdYiLXe6EcjlN9w+SIrBPfah2OwR/6b1o/vFFyjeM4knpAEd/z4G9jVQYUlxuD6BXYIrtSo33khuFKDfuclwcU2WXFqo/dX7uiLgzFo"+
                "WDiv8N6ayOJAhYFVaiykZ6XZl+i24qj5JawpmeB8+OW7uVDKgpX2YfGdrcBY/ca3navKmqq5s/q55uncVRxr9gH8i2z4XSMWZeZc4kXrRrFoZc4lEJ/OnSER"+
                "5eZcetmFYqyb6oWPdKwpfHBeVaQe+6pVYOC6qAKDwUIV4B1UFRgMXVSBwdAx0a07ilmiElGKRT7RV3AWqkAQDR2qgJ9lgHjlKpCZEo4zFRJfUJYTjvdrT0Hz"+
                "tNO9RaanFrmeWtT2EOS6BaULI9MhdSQ5Z1wuVsPny4l6DV4K881ascqw78Gl0KF1cCWUJa5XQqrrxXZk7HrJjRskV/mSqwLJVaHkaqPkqkh8xefzGTuGzeuw"+
                "Kpoqf4wpCTgDsXqaJgEzxzQSnJWJNdlJojg5z5rrVE9xCt6evUnPojhraf9Ie0rTeLXdjNfGZE/bzXhVPMdx3fTPlm/XPGkVU1wvkw+13dizk46D5HrzY+Ea"+
                "O8lSrg/P2TeKA26B68tz0vm1E6fX2IOvV3z3N7S35HElx1jmHIAb/6QVub5f+TQSnCNwG499hbrbPZbi+gGXtYTnyns5aQnOCTjZgLPIbasZTdlzBm5o8RnU"+
                "J7o2U+NwAa538sfI3fecTLXrClx+6ynk9gf8mWpXDdztfdWo+zTOo7j+wNk824u6Ia+I4tyAs037AHX/EC+KGwCc6mIJ6qlDNlLcQOAGFa5BfXeFghqvO88l"+
                "IleVdYHynwdwm5uGo53Qu76UvUHAPZ2bpOXbjdUQ3GDgdlcka/kdXSBlbwhwwU7bUb/AHKTG64l5emIfcrqp6ynuNeAiWg8jd+fKUIrzAq71Ac+dbn9M+eV1"+
                "4FwfnEBO7ZJO2fMGzj+nGbmL/b+l7A3FvLedhNyLj+OnE9ww4L6xPYN2fvs1huKGA1e1VIv2zm+dRXEjgKt99zZyR5ZNbiI4H+D21r9Azq1XCMWNBK700ffI"+
                "PWkeTnGjgDvY62vkkrWBFOcL3Ee/TETdYVkklS+jgcvdGoBceLArxY0Brj1pNnIjRmdT3Fjgxs55D+OamDGN6t844DaUrkLuE59oioPfO0rH7fz6t7l4HMX5"+
                "AXcsnp9XTsWEUdwEjMetDfy8kfcrNY43gMt4cgi5gR4MlQf+wE0p4uf5Y1dsKC4AuVF+qJdOuWcguInAqe+MQm6HQyHFTQJupXcQcte3t1HcZOCix8nRH/67"+
                "LlH1NgU45+beyM1cd4bi4FeMcl2gI3IrPNspbhpw4fU3sN7an/pSfoH5Trn8YS1yigqO4kBXJspqMV63npP1AbrSPYjnDoX2ozhoR9nwkP/55vt8EsUFAjf7"+
                "4Unknn/tQXEzgFuYORX1QXPJfAkC7p17o5FTH7KjuGBcF17wdZmUfpXK0xDg6pYGIbdSaUvZCwXuBz8d6otkKZS9MOCeeEQid9vVi+LCgXuwNgXjn71tIOWX"+
                "mcDlKMqQyzznTHGzgPM4okRuUoIjxc0G7mgMvz+YI/OkuDdxnWkqwbrY1G5P+WUOcD9fK0CuzMmd4iKAq8w9hFxfdhjFzQXu00oV9s/GzoriIoFrm6NFveiZ"+
                "FTWOecB9/+AN5J61qCkuCjj9Isxrplb1I1WX0biPcElFO4Vvfkmtqzrglm1bi/G/H/4jlQcxuI9t24m669WbFDcf55e8maiHfEnmaSxwi0L4/XV0tS813jjc"+
                "/z1Kwnjkp4RT3Fu4LpSNRP3BhV+o/sUDV6IZipzu4D2KWwBcTcJ87P++4/nUvJsAXJ9d/H78zqmbVDwSsX6DtqF+a9ANiksCzq20CnX7L2TUeJOBm/HXTei/"+
                "f3y2kPJzCnA7wp8iVxQQTnELgdvV/Hf0h3fzaKrdRcB5hvPr+GdNoyj/pWK9zY5A7nT0Hir/0oCzc5+A/fq8ipwnFwNntX8E6nt+e061mw7cP8vckPvpFmkv"+
                "A/PvhTfq2872pbglwP2k/w7jsaEhlPLLUuDqQz9CbmkOR3FvA/d+QQtyajcdxS0Dblb9UeSSJrxF9W85cP/eshs5uz/I+Gbi7zf3qOn877cCKv+ygDuVPA85"+
                "j63+FJcN3ILrEcg5D62luBXAuaQFInfw98UUlwNc9Vp+Hee2/0DVWy5w5W38PuexYyvFvYPzeLYDckebh1DtvgvcFpeDmE9fKHtR/luJ88uqCuQKVrhS3Cqc"+
                "x69fRO7918g8zQMuef1x1GMKRPsIfMvFWn4nVMeJn8aLNb9A/q3SYOZ/4QhY4xxIabntm6Z3Gt1/v9v/74IoSfFdp1z0AuoV7xcdiwiFtW/Z0qpvaWg50VLX"+
                "crKloVUvPN32chBoR+HMWTjzEM5U+LiTf0wpFx5Emp8A2gvfyYWnfYqeD4U4IrTrj55s2p9/VhvaVt/Uo1us8f+e6SzLyi15zMK3xj2gqdTNTzb9Al/V8xa+"+
                "ZoVlmGMiyg7Io8udbE7XxDFsqvh1FxdRvXeHbX/38J37kpYcyC6vvsQej1VkODszjIxNqjwcH+Y9PLo8LFVxxXgHvA9LTa040D+jRmetUrkcTr/29o4LqrhS"+
                "try3wycqGafl2NZ7HBd9qMRZPUw9ojIi1OvKkahV1jIHhcrLaFKvYLiwlCsZaTW61AGeDnJjx1gmIsKJiTPuYcPKjB4/ZmzF2PGdIVaMNQY3KjrqWuHi2JhI"+
                "t2CdS1rkvJSbcUesIqvdzJGHTXz/Ao6Jji0fU8/ulpe7yHoUd9aKfPdvhU+k+5ieJJtrRJ6emZNrtPwfjGr7U/AgAAA=";
            using var stream=new MemoryStream(Convert.FromBase64String(sample));
            using var gzip=new System.IO.Compression.GZipStream(stream,System.IO.Compression.CompressionMode.Decompress);
            using var output=new MemoryStream();
            gzip.CopyTo(output);
            var bytes=output.ToArray();
            File.WriteAllBytes(path,bytes);
            var w=FarmSave.Load(path);
            Check(w.Sites.Any(FieldSupplies.Resource)&&w.Sites.Where(FieldSupplies.Resource).All(s=>
                s.Cooldown==0&&s.Pos==WorldQuery.Snap(s.Pos))&&w.SupplyReturns.Count==0,"18 supplies scattered");
            FarmSave.Save(w,path);
            Check(File.ReadAllBytes(path+".pre-18.bak").SequenceEqual(bytes)&&
                Wire.Encode(w).SequenceEqual(Wire.Encode(FarmSave.Load(path))),"18 world upgrade");
        }

        static void Upgrade17(string path)
        {
            const string sample=
                "H4sIAAAAAAACCs2ae1wU1xXHZ5ZdlgVR3g9RQEQF0YiCxWd2EfCZWlAXwQdCleXRWlGIzyZZRRRMqI9kI0hUokjVNB+xihIfcQGJKca6Sw1GTRN8EDVRK6bJ"+
                "x0/1k3TOubvDLuwB/KfN6Loz+/vOufece86dmTt6z05OnJuxtLzQ+a7ftzpDZYX90sNHr13XVm66tn70hpL+26L23+d5nuOEv7jBLi/jutq6kAmpqzN4semO"+
                "W5WefZfrKYLrI3x+zhw36Q3O5AHfRbc7Ntxb+EigAxyncvQ+15HlWe9QVFqKEtOHn3qzKhp+uLl2GH6nrMnaiRalr6Rr8vhORnnZrKyMTBSsDGo0lUoeTp73"+
                "xdnDwmgoWLvYVph8YqeOWXgi2NHqLTvWUVSZD+zaRTzDqgdSC1E1oKrJSpRZivU/fKpcPrFRdMzehiieLbcUoc0FW0eJvXWwIYq9VTBfy2stO5JSVvwM8oWX"+
                "Tc7KzQy3MdZaIY4ClF/TeIEXB/eL/eHYo6gt6yM6Da4gnjOJx6wGNyLiBnY1oKBIGNzImA6Da200sl4cXGuDkfVWg8uZSq09tTH6q97tg87olTzslw7esYhH"+
                "R0XHypU20rPcHEsMW+GcpCLelEywH9p4Mw9KWbTyY8iCzlbA18iI789V5ExUtqz9t/JBwmoVb44B/DOr5ielpSgx5xIT7WstRTtzLoH4ICHWSpSac6m9C4VY"+
                "NwcW303kTcMH+xWbfUa+aBXoVV1UgV5vowrwDKoK9PouqkCv75jo9h3FHIsSkVuKLNFXqGxUgSjqO1QBm2WAeOEqkJgSTmUqJFZQthOOxbWnoHna6d4i11OL"+
                "qp5ajO4hqOoWzBbG/C2I8lDDTkOVUWuoMpwwbjecNZw1vmn4KNBwzvCxodpw0nA80JhvqDYWCPppefuly/aFRriwrIXv9il9HR6KM9MfLVWOfw0Oxa6/Dkdi"+
                "AeOVTSwKraUdCb/e6sQNVkf5VkcbrY4KrI42WR1ttjoCfz4UikbwgO90NRUqLdyULio9cZ01TRdmjqslODsTa7KTQ3FSxporWktxMpO92m7s2TN75vog7clN"+
                "/kZ346+Dyd/obvxVmHw25Xw8xTmyds3TG+mHE7PnEt2NvV7MnrkySHvOzBdVbSfZmuvNOJdaywG3wfVhnPVM3InTKl0g1iuuNKO97HvlKs425wpcxH0jcn0+"+
                "C6slODfgNn34Gep9b/EU5w5cTjbjdE4e0QTnAZzE7yxyb1eOoOx5Ajek8CPUx3pfpvzwAs457QRyt4PGU+16A5dvrEZu75g3qXZ9gPtqzwHUw2pnU5wvcA6P"+
                "d6OuX7OZ4voC56gpQz1qSjDF+QGnuFCEevqATRTXD7iAgnWo7yqVUf72Z9wi5CpyGqj4+QO3tS4U7Uy9+RJlLwC4Bwmp0azdZCXBBQK3qzQtmt37xVD2BgA3"+
                "2eMd1Bu4fZS/QZinx/YglzhxPcUNBC7eeBC5ls+HUFwwcMZWxp388R4Vl0HAebceQ87HK5OyNxi4qNzLyF3wbaLsDcE4x7Uil/GI9DcE829oM3Kn/nyR4kKB"+
                "+1RvNwkOH80/RXFD0d60+2hvo/9ZigsDrqF6WB0chrf1o8ZtGHD1rsHI7fxGQ3HDgfvuUChymhMLqbi8BNzAvkHIjTjcRnEjgNsyoT/6yxexbxtcOHCrng1B"+
                "/U+PwyhuJHAFJU6ot7aGUNwo4FokA1CX73WgOHgykqf8zObx/TOX1BFcJM4b7jOQS8pNprjRwNkbLiF3Zp891e6vgEutaUAuJc2H4qKAm3brAXK3AuQUNwa4"+
                "o7KjyD0KkVDcWOCcevVFfXHcNiqvxgFXsqUfcgdSjlDceKyPNb2RezuCrLcJwCUVs7idvn2Q4uB5R95cEIvcW6+WUtzLwM2tYI8I388cSfmrxPGtPIOc+z+C"+
                "KA7yV/5TYAlyq4tHUBzo8v5qtvDxlyYXKg/gfPk+RRZbIMl+RvkRA5yu6SHWT+xzV8peLHCXPtGgHrJoBVW/cThveC9GLuOUN8VNBi64TI3cx9oQipsCnMvT"+
                "cRiPljkOFDcVuAl5M5B7rdmZ4qZh3udexnhUSdwpf6cDd/BIG3Lhic4UNwM4t6P/Qc4hJYDiXgEuqOVr7Jd8z11qPH6NeT+JQz/OeBopbibGb/dTtOd4/gHF"+
                "/Qa4mpYo7JfHP7P0BBcP3I3TQ5Dbk15DcQnAvTxyF7ZrvOtK5eks4EZl7EWur5s/xc3G+SooH9vbctuPit8c4B6l/wu5xHn+FKcGrvXqTYzHpShfqt1E4E7K"+
                "7dDOkephFDcXuOlXatHeyfmDKS4JuBMNY9Bey9/IfEkG7pNINr+s1Mgpbh5wV9zGoi5J4yluPnDL/fzYfDCSvG4twHnyWQZy74VNpLiFwDX1f4TzQZwXOV+l"+
                "YB1drEZ79S7fUfm3CLiKew3IrborpfxIBS5TzepjhpL0Nw24677sPmxjNcn9Fri2CRJ2v3FsGDUfLAbuseIh9v/rqiSKWwLczHo2XvOSr1H3G+nAXUifjXGT"+
                "Nn5F2dMA98MHs5ArKXlKcRnA+ZfGIRf/0I4aj0ys83y24qJp9qDikgVc2DL23DH7kITisoH7Zh97TtFtHU5xv8Pr/t7nWJfXi9yo/v0euFPuHyDnPr4XxS3F"+
                "60ybjI3HaY7i/gDc31tPor3JXmTeLwPO88sA1B31V6k8zQFuUMxo5G7caaS45Zh/N9h9YtudJxS3AueDdaxd/ROOil8uxuWJA+oLp+2l5t08fD4/L0NuaIov"+
                "1e6r+JzsvwHzqVE+nIrLSuD44lLM4+z3+lH9WwWcOjYQ9aXPyfxbjfk31gu5uoFfUvm8BvM+S4HctzucJxHrIEVsreaxKR56FcFtYZxe2YnjWoudYnjbb6Oq"+
                "VJbvASy1SHYKH8j9vzfWU68Y6tXa7fMKMXhl5iX2zt2W/K+7/QuI3C9l8Kzeskpe7FSLbQmh8C6G7UatocZwzFBlOG6oMWpFKthVpN3EPU9xz1/cU+DKKVvx"+
                "lIprmua+uoi/ScWFQ1lXL3t7tLFF0EvN+4WHsvC6Hp1iL67981JbEbPxqzB5mKrcvEjKapt/gciznx0kwh8HqcPFvwpXT16cYao4lVqTmnil0ledrOH4ZHW7"+
                "CS2X9G7Zkov2nI8ubfqdz9OnFCdqktMUujKhUCV8/LZCj5W6Azpfjc5xrZAicC8qkfl4xEoqjLzC0bMi6fi93aMD82TRTfYDdPwGTqXSbk9VlSdkX7/q7fl6"+
                "lkGnLZ/l5ppgn+8WLAlWC60pOG3+jlMZpaFZg0ODR2u58tRATn1Iyx0WHscGvi9EXBfNqTMknLoZXmDBCx/P5EHB2vj3swtS4pqT0+s8d7yj2hG3XaswDz2k"+
                "UrpaJXzUquQ9pdL0Q06crCfZa0f+hwM7XNzubVqUNpeHNHNZbp4Qtv8C6/+3hjIhAAA=";
            using var stream=new MemoryStream(Convert.FromBase64String(sample));
            using var gzip=new System.IO.Compression.GZipStream(stream,System.IO.Compression.CompressionMode.Decompress);
            using var output=new MemoryStream();
            gzip.CopyTo(output);
            var bytes=output.ToArray();
            File.WriteAllBytes(path,bytes);
            var w=FarmSave.Load(path);
            Check(w.CapySpot==default&&w.CapyClock==0&&w.Workers.All(p=>p.Emote==0&&p.EmoteTime==0),"17 defaults");
            FarmSave.Save(w,path);
            Check(File.ReadAllBytes(path+".pre-17.bak").SequenceEqual(bytes)&&
                Wire.Encode(w).SequenceEqual(Wire.Encode(FarmSave.Load(path))),"17 world upgrade");
        }

        static void Upgrade16(string path)
        {
            const string sample=
                "H4sIAAAAAAACCu2Ze1QU1x3HZ5ZdVkARkaeKPOSh8YngAw3srDwEQ8wi7oqKCCoIEpVnBGnDwxdqiKCohQjhWCBqxGDwgae1LKixGk8Fk7SJraKmWnKiiY+U"+
                "tNWY7u83u+Ms7A/wr/SP7jmwM/v9zO/e3+PeO3PHIXqxZkqZ5WnVnT2fnY+eylzafXra7eZHbh8H5Vz+u+Xem98eiBnLsiwjfHTHbNdvpAo8KYYf8KhgWxvD"+
                "iCkZ09enD5mQ+rqCZVhCatTy3zValrxa/51vOGb76HbPhq11fxIG48NZOrb0ZFm+dygqxKJE/8eG325Uwg+3N07A77jclP1oURqZmJTF9jLKyhakrE5Gwchg"+
                "UlK9goWLl3x59oguYRaMkDTJeHlgr46JPNHZKdCKO9ZT5AwnZi9EvMKoB1KRyLk3XjMSZWLx3D//qEgPvCw4Zm5CFK6Wi0VoM3bXVKG3g0yIQm8teF9rWsUd"+
                "iXuv5CnUCysLS8lMnmIi1wW6OOqgTc2XL7JCcr/87RTs0YwdhX69kqsTW/Rik1Fy/fz+il113bJdl1z/4B7JNTbqf05IrrFB/3NGycU2WXFpY/Q37BuKzmgV"+
                "LBxXeO9ezqKjgmM1ChPlWWOIJYateGHMdlZfTHA87vLtLBjKgpXusbG9rYCv/n5PWmrTAhW3Nv6guB+Vw7GGGMC/Bc3PFWJRYqglXjRvFYtmhloC8X5UiJEo"+
                "NdTSiy4U47ipW/kPDatPHxzXbnPyfdlRoOX6GAVarYlRgFdQo0Cr7WMUaLU9C928p5gmGiJyscgXegZnYhQIorbHKOBnGSBeehRI9AXH6QcSP6BMFxwf14GC"+
                "hmmnf4vMQC1yA7WoHCDI9QsaL4RMj9IxqjndcrERvl9M1Hl4Ksw3vxKrDPtrOBU69DacCcMS1yuh1AvEdiRsodGFRUZnm4zONhudbTE622p0tk18hv6scDRj"+
                "2Nweq6J+5E/RFwGnJVZP/SRg4JhWgjPjWYOdNIqT8qxhnBZTnIy3Z6PXVRRnztszVD3Zrlzvr7Iffwfp/VX246+F3meun/5Z8u3W6LkCirPS21P2Y2+wsR+k"+
                "v0N4X7jWXrIxZ81zNq3ihJvghvKc8fzaiytQ2ECsMz7/M9pb01XDMaa5YcD5fdOB3NAr41sJzha4rQ1XUB9xh6W44cClreG5vVZ2SoKzA04y8ixye+onU/bs"+
                "gfMpPoN6gONVyg8H4IYknELua4/ZVLuOwG3qOInc+zN3Uu06AXezug718a3RFOcM3KCHVahrc7dR3AjgLJPeQ33GXE+KGwmcxcXtqCe6b6W4UcC5bslDvbJC"+
                "RvnrwnPLkatNu0DFbzRwu9rGoZ3w25Moe67A3Y+KV/LtLlYQnBtwlRUJSv6OLpiy5w5cmF056heYg5S/HlinTdXIaQILKW4McKqOQ8jd+sKH4jyB67jLc6e7"+
                "u6i4eAHneLcJOSeHZMqeN3AzMq8id9H5GmXPB7iW4zdw/M6+GjaH4MZi3f9Hju2lRfpS3Djgkpy9+PV2fjjFvQLcgRuuqB/rHNxGcOOBSw1xR2731R8pfycA"+
                "d8lvOnKZlywpexOB2+ljh5zbZ99Q9iYBF/zvGLTzzrE3qHqZDJxZ6SLk0rMfUHGeAtzmx4/RTkDRnyh7vsDts3qAenv3A4qbChz7/mjsv/8PKspfeN6RP1q9"+
                "EjnfWSsozh84L09+PR/ybjzFTQPuyKpRqF93dqfyOx24uRG2yA3pnEhxM4CrV7kg97eiyRQ3E7iDZpGoS3InUnkLAM7JKRa52mw1xc0Cru3hq8hNOD6H4mYD"+
                "t/jCMuQaQkdS3KvAneX4On609gHFwVOM/F6lOXIZDlIqzkHARXg4oZ7V9i1lD+Y7+Vr356j/NOYOxUFdyn2PmmE9TSixp+KsxPk5NgK5hi4pxcHv8lNb5yF3"+
                "tsuN4oKBa7zBrwcPdo6huBDgZirOI6eaO5yKSyhwpbvuIFc1SkZxYcAFNP6InO1FO4qbC1x1/V+Qu7L6FYoLB+7pp0NRf31HBDUuI4B7fM4ZOfNAT4qbB5z0"+
                "NIfxGPkslOJeA27j0hDkXDLI+5dInNckTZj/wpsXqDp4Hbjhb3ei7iJtobj5wBV6NKA+++l9insDuJCYBNS7E2Kp/KqAS1jLr6fBk5ZRXBRw3p9cQj+35nZQ"+
                "7S4ALr+kE7mbR+5RXDSul/m3kNtz5DzFLcT1I/JT5H5fdozi1Li+jQ7F/J6Z2qElOA1w2+cvRG7lDi/K3iLgqk7x47E2oJPKbwxwT2IlyB1t7qK4xcCdKPFG"+
                "7l0florzEuCif+7E9Sp/qT1V90uBG8EVI3fJg5yvYnF8RI/i1zd7F4pbBlzMk0cYj+WWzlT/4oBLz7NGOx+es6M4eJSVx5fx+a+/O4Hi4jEfcbNQr4z6iMpb"+
                "At4PneH9dAz7HZW3FVinQV2oL/ruOsWtBO6DtGeoB7XvorhVeN+Zn4dxTn5KrpeJOO8yH2CcdwdYUXFOAm7wsmzkfj5pQXGrgSufVo/cH9pHU1wycOGWyajn"+
                "XSaf31LwfvdiOvrZWj2RsrcGuE7rAOQ6XdwpLhW4dUXvILffypPi3sT1o6EaucCvp1HcWuCud/LzQN2JICrO6/C57KPTyB3812sUtx44Reke5L73IO9304D7"+
                "6jE/3x/tJusgHZ/z1ml47vwhissA7vm1aOT2x2VTXCbmbZ8SuUOqNorLAm7JT64YN+33JRSXDZx1liNyp94Kori3gPsuYyxyO7JyKG4DcDk3+Lza2AZQXA7e"+
                "Xx1bzz/3bH5GzX+5+Ly6gF+fp785TPReC957sabfCTVy4t14seYfzL9VcmP+Fz7r8uyDKe1m9445Rr3/5bv8/y6IChTfc0pFL58Gfqnos4pQWJv2so6C9ub2"+
                "pvbG9hPtzR0Fwqa25zCBthWO7IWj0cKRBe5y8ruTUmH/0bDxZyP8JhU2+WQD8qKvj0q5pv5EW1XJWaVU0tQ2oEvM8f+BOSzLSk1FzMSvDPNQP8ING5r+wS8b"+
                "ef3vwsLHMaoU9a2y0iTvxMQWRqZJFV3FqdRqe9nIU4eT4xd+pdkQvGrZYcbdwr4Odm/YW6rShbI4+zmhIfUhFTKGgaUwUR6eUmSfethayrp/HmIXX6hJ1IRK"+
                "9sqYKpbh2gq4svQ0bYq3wxfDbM84N3KRkXtT55Wwm1hLttxb19pm3RPT8XXqyjq1i7edg5aJ193tVMSVM7m6u9Vy3R1XlK5d7xEq5rDuLtychbcsSV7hXGXt"+
                "PfWSpOOfOFxgqtT7NClhKZoAw7sP8NJc92xUlKVWVag1jPok+2Jnt6+wmZFv+c1w79lav2dsGBHS5PWZWbpG/wuuqFzTyiAAAA==";
            using var stream=new MemoryStream(Convert.FromBase64String(sample));
            using var gzip=new System.IO.Compression.GZipStream(stream,System.IO.Compression.CompressionMode.Decompress);
            using var output=new MemoryStream();
            gzip.CopyTo(output);
            var bytes=output.ToArray();
            File.WriteAllBytes(path,bytes);
            var w=FarmSave.Load(path);
            Check(w.Works.Livery!=null&&w.Works.Livery.Installed==0&&!w.Trade.RaidTrip,"16 defaults");
            FarmSave.Save(w,path);
            Check(File.ReadAllBytes(path+".pre-16.bak").SequenceEqual(bytes)&&
                Wire.Encode(w).SequenceEqual(Wire.Encode(FarmSave.Load(path))),"16 world upgrade");
        }

        static void DeleteSlots()
        {
            string folder=Directory.CreateDirectory(Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N"))).FullName;
            string FileAt(int slot)=>FarmSave.SlotPath(slot,folder);
            try
            {
                byte[] content={21,42,63};
                for(int i=1;i<=3;i++)File.WriteAllBytes(FileAt(i),content);
                string deleting=FileAt(2);
                var stamp=FarmSave.SlotStamp(2,folder).Value;
                File.WriteAllBytes(FarmSave.PhotoPath(deleting),content);
                File.WriteAllBytes(FarmSave.PhotoPath(deleting)+".new",content);
                File.WriteAllBytes(FarmSave.PhotoPath(FileAt(1)),content);
                File.WriteAllBytes(deleting+".pre-13.bak",content);
                File.WriteAllBytes(deleting+".bak",content);
                Check(!FarmSave.TryDeleteSlot(2,folder,stamp.AddSeconds(-1))&&File.Exists(deleting+".bak"),"stale slot");
                File.WriteAllBytes(deleting+".new",content);
                if(Application.platform==RuntimePlatform.WindowsEditor)
                {
                    foreach(var name in new[]{deleting,deleting+".new",deleting+".bak"})
                    using(File.Open(name,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                    {
                        Check(!FarmSave.TryDeleteSlot(2,folder,stamp)&&File.Exists(deleting),"locked file "+name);
                        Check(File.Exists(deleting+".bak"),"keep recovery file when busy");
                    }
                }
                File.WriteAllBytes(deleting+".new",content);
                Check(FarmSave.TryDeleteSlot(2,folder,stamp)&&FarmSave.SlotStamp(2,folder)==null&&
                    !File.Exists(deleting+".bak")&&!File.Exists(deleting+".new")&&!FarmSave.TryDeleteSlot(2,folder,stamp),"free once");
                Check(!File.Exists(FarmSave.PhotoPath(deleting))&&!File.Exists(FarmSave.PhotoPath(deleting)+".new"),"remove picture");
                foreach(string other in new[]{FileAt(1),FileAt(3),deleting+".pre-13.bak",FarmSave.PhotoPath(FileAt(1))})
                    Check(File.ReadAllBytes(other).SequenceEqual(content),"untouched neighbour or migration copy");
            }
            finally
            {
                foreach(string file in Directory.GetFiles(folder))File.Delete(file);
                Directory.Delete(folder);
            }
        }

        public static void Run()
        {
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".test");
            void Reject(byte[] bytes,string detail)
            {
                File.WriteAllBytes(path,bytes);
                try { FarmSave.Load(path); throw new Exception("Accepted "+detail); }
                catch(InvalidDataException) {}
                Check(bytes.SequenceEqual(File.ReadAllBytes(path)),detail+" modified on load");
            }

            try
            {
                Upgrade(path,true);
                Upgrade(path,false);
                Upgrade10(path);
                Upgrade11(path);
                Upgrade12(path);
                Upgrade13(path);
                Upgrade14(path);
                Upgrade15(path);
                Upgrade16(path);
                Upgrade17(path);
                Upgrade18(path);
                DeleteSlots();
                foreach(string version in new[]{"0E","0F","10","11","12","13","14","15","16","17","18"})
                    Check(File.Exists(path+".pre-"+version+".bak"),"versioned migration backup "+version);
                var world=Farm.Create(1978);
                var worker=Farm.Join(world,1,"A");
                worker.Profile="host";
                worker.HoldItem(ItemId.WateringCan);
                var digest=FarmSave.Save(world,path);
                var current=File.ReadAllBytes(path);
                byte[] first={1,2,3},second={4,5,6,7};
                Check(FarmSave.ReadPhoto(path)==null,"slot without picture");
                FarmSave.WritePhoto(path,digest,first);
                Check(FarmSave.ReadPhoto(path).SequenceEqual(first)&&File.ReadAllBytes(path).SequenceEqual(current),
                    "optional picture leaves world bytes alone");
                var damaged=File.ReadAllBytes(FarmSave.PhotoPath(path));
                damaged[damaged.Length-1]^=1;
                File.WriteAllBytes(FarmSave.PhotoPath(path),damaged);
                Check(FarmSave.ReadPhoto(path)==null,"damaged photo");
                FarmSave.WritePhoto(path,digest,first);
                Check(BitConverter.ToInt32(current,0)==FarmSave.CurrentFormat,"version");
                var loaded=FarmSave.Load(path).Workers.Single();
                Check(loaded.Profile==worker.Profile&&loaded.Pack.Held.Id==ItemId.WateringCan,"profile and active item");

                world.Day++;
                var next=FarmSave.Save(world,path);
                Check(FarmSave.ReadPhoto(path)==null,"old image rejected after a new save");
                FarmSave.WritePhoto(path,next,second);
                FarmSave.WritePhoto(path,digest,first);
                Check(FarmSave.ReadPhoto(path).SequenceEqual(second),"late picture cannot replace a newer one");
                Check(current.SequenceEqual(File.ReadAllBytes(path+".bak")),"previous save");
                foreach(int version in new[]{0x5659530C,0x5659530D,FarmSave.CurrentFormat+1})
                {
                    var bytes=(byte[])current.Clone();
                    BitConverter.GetBytes(version).CopyTo(bytes,0);
                    Reject(bytes,"other version");
                }
                current[current.Length-1]^=1;
                Reject(current,"checksum");
                Reject(new byte[3],"truncated header");
                world.Islands=1;
                FarmSave.Save(world,path);
                Reject(File.ReadAllBytes(path),"retired islands");
            }
            finally
            {
                File.Delete(FarmSave.PhotoPath(path));File.Delete(FarmSave.PhotoPath(path)+".new");
                File.Delete(path);File.Delete(path+".bak");File.Delete(path+".new");
                foreach(string version in new[]{"0E","0F","10","11","12","13","14","15","16","17","18"})File.Delete(path+".pre-"+version+".bak");
            }
        }
    }
}
