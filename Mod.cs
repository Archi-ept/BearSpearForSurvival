using V = System.Numerics.Vector3;
using System.Collections.Generic;
using System;
using System.Reflection;
using MelonLoader;

[assembly: MelonInfo(typeof(BearSpearForSurvivalMod), "BearSpearForSurvival", "1.0.0", "Archi & Codex")]
[assembly: MelonGame("Hinterland", "TheLongDark")]
public sealed class BearSpearForSurvivalMod : MelonMod
{
    const string Id = "GEAR_BearSpear";
    static BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static Type Game(string name) => Type.GetType("Il2Cpp." + name + ", Assembly-CSharp", true);
    static MethodInfo Method(Type t, string name, params Type[] p) => t.GetMethod(name, Flags, null, p, null) ?? throw new MissingMethodException(t.Name, name);
    static object Call(Type t, string name, object target = null) => Method(t, name).Invoke(target, null);
    static void Log(string msg) => BearSpearForSurvival.Combat.Report(msg);
    long due;
    int tries;
    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
            return;
        if (sceneName.StartsWith("MainMenu") || sceneName == "Empty")
        {
            inventoryCount = null;
            pending = 0;
            due = 0;
            tries = 0;
            return;
        }

        if (sceneName.EndsWith("_SANDBOX", StringComparison.OrdinalIgnoreCase))
        {
            inventoryCount = null;
            pending = 0;
            due = Environment.TickCount64 + 4000;
            tries = 5;
        }
    }

    void Setup()
    {
        var gm = Game("GameManager");
        if ((bool)Call(gm, "IsMainMenuActive") || (bool)Call(gm, "get_m_IsPaused") || (bool)Call(gm, "IsStoryMode"))
            return;
        var pm = Call(gm, "GetPlayerManagerComponent");
        if (pm == null || Call(Game("PlayerManager"), "GetControlMode", pm).ToString() != "Normal")
            return;
        var inv = Call(gm, "GetInventoryComponent");
        if (inv == null)
            return;
        var gear = Method(Game("Inventory"), "GetBestGearItemWithName", typeof(string)).Invoke(inv, new object[] { Id });
        Watch(inv);
        Log("Auto setup. No item grant.");
        Recipes(gear);
    }

    Func<string, int> inventoryCount;
    int previous;
    long poll, pending;
    void Watch(object inventory)
    {
        try
        {
            inventoryCount = (Func<string, int>)Method(Game("Inventory"), "GetNumGearWithName", typeof(string)).CreateDelegate(typeof(Func<string, int>), inventory);
            previous = inventoryCount(Id);
            poll = Environment.TickCount64 + 350;
            Log("Drop watch armed count=" + previous);
        }
        catch (Exception e)
        {
            inventoryCount = null;
            Log("Drop watch unavailable: " + e.GetBaseException().Message);
        }
    }

    void CheckDrop()
    {
        long now = Environment.TickCount64;
        if (inventoryCount == null || now < poll)
            return;
        poll = now + 350;
        try
        {
            var gm = Game("GameManager");
            if ((bool)Call(gm, "IsMainMenuActive") || (bool)Call(gm, "IsStoryMode"))
            {
                inventoryCount = null;
                pending = 0;
                return;
            }

            if ((bool)Call(gm, "get_m_IsPaused"))
                return;
            int n = inventoryCount(Id);
            if (n < 0)
                return;
            if (n < previous)
            {
                pending = now + 300;
                Log("Drop detected " + previous + " -> " + n);
            }
            else if (n > previous)
                pending = 0;
            previous = n;
            if (pending == 0 || now < pending)
                return;
            var pm = Call(gm, "GetPlayerManagerComponent");
            if (pm == null || Call(Game("PlayerManager"), "GetControlMode", pm).ToString() != "Normal")
                return;
            pending = 0;
            Log("Ground check automatic");
            Ground();
        }
        catch (Exception e)
        {
            inventoryCount = null;
            pending = 0;
            Log("Drop watch stopped: " + e.GetBaseException());
        }
    }

    public override void OnUpdate()
    {
        CheckDrop();
        if (due != 0 && Environment.TickCount64 >= due)
        {
            due = --tries > 0 ? Environment.TickCount64 + 3000 : 0;
            try
            {
                Setup();
            }
            catch (Exception e)
            {
                due = 0;
                Log("Auto setup stopped: " + e.GetBaseException());
            }
        }
    }

    static object Read(object o, string name, bool func = false)
    {
        if (o == null)
            return null;
        try
        {
            return Call(o.GetType(), (func ? (name.StartsWith("Should") ? "" : "Get") : "get_") + name, o);
        }
        catch (Exception e)
        {
            Log(name + " read failed: " + e.GetBaseException().Message);
            return null;
        }
    }

    static Type Tld(string n) => Type.GetType("Il2CppTLD.Gear." + n + ", Assembly-CSharp", true);
    static object Index(object list, int i) => Method(list.GetType(), "get_Item", typeof(int)).Invoke(list, new object[] { i });
    static void Write(object o, string name, object value)
    {
        var set = o.GetType().GetProperty(name, Flags)?.GetSetMethod(true) ?? throw new MissingMemberException(name);
        set.Invoke(o, new[] { value });
    }

    void Recipes(object gear)
    {
        var mgr = Call(Tld("BlueprintManager"), "get_Instance");
        var list = Read(mgr, "m_AllBlueprints") ?? Read(mgr, "AllBlueprints", true);
        if (list == null)
        {
            Log("No blueprint list.");
            return;
        }

        int total = (int)Read(list, "Count");
        Log("Blueprint list=" + total);
        if (total < 1 || total > 5000)
            return;
        var found = new System.Collections.Generic.Dictionary<string, object>();
        for (int i = 0; i < total; i++)
        {
            var bp = Index(list, i);
            if (bp == null)
                continue;
            string name = Call(bp.GetType(), "get_name", bp) as string;
            if (name != "BLUEPRINT_GEAR_BearSpear_A" && name != "BLUEPRINT_GEAR_SpearHead_A")
                continue;
            var result = Read(bp, "m_CraftedResultGear");
            string target = (string)Read(result, "name");
            Log(name + " result=" + target + " location=" + Read(bp, "m_RequiredCraftingLocation") + " min=" + Read(bp, "m_DurationMinutes") + " storyOnly=" + Read(bp, "m_AppearsInStoryOnly") + " locked=" + Read(bp, "Locked"));
            if (target != (name.Contains("SpearHead") ? "GEAR_SpearHead" : Id))
                continue;
            var req = Read(bp, "m_RequiredGear");
            int len = Convert.ToInt32(Read(req, "Length"));
            if (len < 1 || len > 30)
            {
                Log("Skipping recipe with missing requirements.");
                continue;
            }

            bool valid = true;
            for (int j = 0; j < len; j++)
            {
                var row = Index(req, j);
                var mat = Read(Read(row, "m_Item"), "name");
                Log("material " + mat + " x" + Read(row, "m_Count"));
                if (mat == null)
                    valid = false;
            }

            if (valid)
                found[target] = bp;
        }

        Log("Validated recipes=" + found.Count);
        if (found.Count == 2)
        {
            foreach (var bp in found.Values)
            {
                Write(bp, "m_AppearsInStoryOnly", false);
                Write(bp, "m_IgnoreLockInSurvival", true);
                Log(Read(bp, "name") + " disabled=" + Read(bp, "ShouldDisableForCurrentMode", true) + " lockedForSurvival=" + Method(bp.GetType(), "IsLocked", typeof(bool)).Invoke(bp, new object[] { false }));
            }
        }

        if (!found.TryGetValue(Id, out var recipe))
            return;
        due = 0;
        var prefab = Read(recipe, "m_CraftedResultGear");
        var data = Read(prefab, "GearItemData") ?? Read(gear, "GearItemData");
        if (data == null)
        {
            Log("No item data");
            return;
        }

        var so = Type.GetType("UnityEngine.ScriptableObject, UnityEngine.CoreModule", true);
        var simple = Tld("GearItemInventoryIconSimpleData");
        var texture = TryColor();
        if (texture == null)
            texture = Read(recipe, "CraftingIcon", true);
        if (texture == null)
        {
            Log("Missing texture");
            return;
        }

        if (icon == null || !Alive(icon))
            icon = Generic(so, "CreateInstance", simple);
        if (icon == null)
            return;
        Write(icon, "m_Icon", texture);
        Write(data, "m_IconData", icon);
        if (gear != null)
        {
            var actual = Read(gear, "GearItemData");
            if (actual != null && !ReferenceEquals(data, actual))
                Write(actual, "m_IconData", icon);
        }

        Log("Icon assigned. color=" + (texture == color) + " available=" + (Read(gear ?? prefab, "InventoryIconTexture", true) != null));
    }

    static object icon, color;
    static bool Alive(object o)
    {
        var u = Type.GetType("UnityEngine.Object, UnityEngine.CoreModule", true);
        return (bool)Method(u, "op_Implicit", u).Invoke(null, new[] { o });
    }

    static object TryColor()
    {
        try
        {
            if (color != null && Alive(color))
                return color;
            using var stream = typeof(BearSpearForSurvivalMod).Assembly.GetManifestResourceStream("Spear.rgba");
            var pixels = new byte[512 * 512 * 4];
            if (stream == null || stream.Length != pixels.Length)
                throw new Exception("RGBA size");
            int pos = 0;
            while (pos < pixels.Length)
            {
                int n = stream.Read(pixels, pos, pixels.Length - pos);
                if (n == 0)
                    throw new Exception("EOF");
                pos += n;
            }

            var tex = Texture(512, 512, pixels);
            color = tex;
            return tex;
        }
        catch (Exception e)
        {
            color = null;
            Log("Color fallback: " + e.GetBaseException().Message);
            return null;
        }
    }

    static object Texture(int w, int h, byte[] pixels)
    {
        if (pixels.Length != w * h * 4)
            throw new ArgumentException("Invalid RGBA size");
        var type = Type.GetType("UnityEngine.Texture2D, UnityEngine.CoreModule", true);
        var format = Type.GetType("UnityEngine.TextureFormat, UnityEngine.CoreModule", true);
        var load = Method(type, "LoadRawTextureData", typeof(IntPtr), typeof(int));
        var apply = Method(type, "Apply", typeof(bool), typeof(bool));
        var tex = Activator.CreateInstance(type, new object[] { w, h, Enum.Parse(format, "RGBA32"), false });
        var handle = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);
        try
        {
            load.Invoke(tex, new object[] { handle.AddrOfPinnedObject(), pixels.Length });
        }
        finally
        {
            handle.Free();
        }

        apply.Invoke(tex, new object[] { false, true });
        return tex;
    }

    static Type U(string n) => Type.GetType("UnityEngine." + n + ", UnityEngine.CoreModule", true);
    static void Fill(object mesh, string key, Type element, object[] values)
    {
        var t = mesh.GetType().GetProperty(key).PropertyType;
        var a = Array.CreateInstance(element, values.Length);
        for (int i = 0; i < values.Length; i++)
            a.SetValue(values[i], i);
        Write(mesh, key, t.IsArray ? a : Activator.CreateInstance(t, new object[] { a }));
    }

    static object palette;
    static void Restore(object go, object r)
    {
        var ext = Read(Read(r, "bounds"), "extents");
        if (!(Read(ext, "sqrMagnitude")is float q))
        {
            Log("No bounds value");
            return;
        }

        if (q > 0.0001f)
        {
            Log("Existing model retained");
            return;
        }

        object Component(string method)
        {
            foreach (var m in go.GetType().GetMethods())
                if (m.Name == method && m.IsGenericMethodDefinition && m.GetParameters().Length == 0)
                    return m.MakeGenericMethod(U("MeshFilter")).Invoke(go, null);
            throw new MissingMethodException(method);
        }

        var filter = Component("GetComponent") ?? Component("AddComponent");
        var old = Read(filter, "sharedMesh");
        Log("Original vertices=" + Read(old, "vertexCount"));
        if (Read(old, "vertexCount")is int count && count > 0)
        {
            var e = Read(Read(old, "bounds"), "extents");
            if (!(Read(e, "sqrMagnitude")is float s) || s > 0.0001f)
                return;
        }

        var tr = Read(go, "transform");
        var v = U("Vector3");
        var uv = U("Vector2");
        var inv = Method(tr.GetType(), "InverseTransformDirection", v);
        object Vec(V p) => Activator.CreateInstance(v, p.X, p.Y, p.Z);
        V Local(V p)
        {
            var a = inv.Invoke(tr, new[] { Vec(p) });
            float Get(string n) => (float)v.GetField(n).GetValue(a);
            return new V(Get("x"), Get("y"), Get("z"));
        }

        var x = Local(V.UnitX);
        var y = Local(V.UnitY);
        var z = Local(V.UnitZ);
        var points = new List<object>();
        var coords = new List<object>();
        var indices = new List<object>();
        using var raw = typeof(BearSpearForSurvivalMod).Assembly.GetManifestResourceStream("World.bin");
        using var reader = new System.IO.BinaryReader(raw);
        int countV = reader.ReadInt32();
        if (countV < 3 || countV > 30000 || countV % 3 != 0 || raw.Length != 4 + 20 * countV + 4194304)
            throw new Exception("Invalid model");
        var makeV = v.GetConstructor(new[] { typeof(float), typeof(float), typeof(float) });
        var makeUV = uv.GetConstructor(new[] { typeof(float), typeof(float) });
        for (int i = 0; i < countV; i++)
        {
            V local = x * reader.ReadSingle() + y * (reader.ReadSingle() + .055f) + z * reader.ReadSingle();
            points.Add(makeV.Invoke(new object[] { local.X, local.Y, local.Z }));
            coords.Add(makeUV.Invoke(new object[] { reader.ReadSingle(), reader.ReadSingle() }));
            indices.Add(i);
        }

        if (palette == null || !Alive(palette))
            palette = Texture(1024, 1024, reader.ReadBytes(4194304));
        var mesh = Activator.CreateInstance(U("Mesh"));
        Fill(mesh, "vertices", v, points.ToArray());
        Fill(mesh, "uv", uv, coords.ToArray());
        Fill(mesh, "triangles", typeof(int), indices.ToArray());
        Call(mesh.GetType(), "RecalculateNormals", mesh);
        Call(mesh.GetType(), "RecalculateBounds", mesh);
        Write(filter, "sharedMesh", mesh);
        Log("Ground model installed vertices=" + Read(mesh, "vertexCount") + " bounds=" + Read(r, "bounds"));
        var mat = Read(r, "material");
        if (mat != null)
            Write(mat, "mainTexture", palette);
        Log("Ground palette applied=" + (mat != null));
    }

    static object Generic(Type t, string name, Type arg)
    {
        foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            if (m.Name == name && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == 1 && m.GetParameters().Length == 0)
                return m.MakeGenericMethod(arg).Invoke(null, null);
        throw new MissingMethodException(t.FullName, name + "<T>()");
    }

    static void Renderers(object gear, bool repair)
    {
        int total = 0, enabled = 0;
        foreach (string key in new[]
        {
            "m_MeshRenderers",
            "m_SkinnedMeshRenderers"
        }

        )
        {
            var arr = Read(gear, key);
            int len = Convert.ToInt32(Read(arr, "Length"));
            Log(key + " count=" + len);
            if (len < 1 || len > 64)
                continue;
            for (int i = 0; i < len; i++)
            {
                var r = Index(arr, i);
                if (r == null)
                    continue;
                total++;
                var go = Read(r, "gameObject");
                var active = Read(go, "activeInHierarchy");
                var visible = Read(r, "enabled");
                Log("Mesh " + Read(go, "name") + " active=" + active + " enabled=" + visible + " layer=" + Read(go, "layer") + " forcedOff=" + Read(r, "forceRenderingOff") + " scale=" + Read(Read(go, "transform"), "lossyScale"));
                if (repair)
                    Log("Bounds=" + Read(r, "bounds") + " material=" + Read(Read(r, "sharedMaterial"), "name"));
                if (repair && active is true)
                {
                    if (key == "m_MeshRenderers")
                        try
                        {
                            Restore(go, r);
                        }
                        catch (Exception e)
                        {
                            Log("Ground restore failed: " + e.GetBaseException());
                        }

                    if (visible is false)
                    {
                        Write(r, "enabled", true);
                        enabled++;
                    }

                    if (Read(r, "forceRenderingOff")is true)
                    {
                        Write(r, "forceRenderingOff", false);
                        enabled++;
                    }
                }
            }
        }

        Log("Renderers=" + total + " flags corrected=" + enabled);
    }

    static void Ground()
    {
        var inv = Call(Game("GameManager"), "GetInventoryComponent");
        if (inv != null)
            Log("Ground check backpack count=" + Method(Game("Inventory"), "GetNumGearWithName", typeof(string)).Invoke(inv, new object[] { Id }));
        var unity = Type.GetType("UnityEngine.Object, UnityEngine.CoreModule", true);
        var items = Generic(unity, "FindObjectsOfType", Game("GearItem"));
        int len = Convert.ToInt32(Read(items, "Length")), found = 0;
        if (len > 50000)
        {
            Log("Scene too large");
            return;
        }

        var name = Method(Game("GearItem"), "get_name");
        for (int i = 0; i < len; i++)
        {
            var gi = Index(items, i);
            if (gi == null)
                continue;
            string id = (string)name.Invoke(gi, null);
            if (id != Id && id != Id + "(Clone)")
                continue;
            Log("Candidate " + id + " carried=" + Read(gi, "m_InPlayerInventory") + " previouslyCarried=" + Read(gi, "m_BeenInPlayerInventory") + " containerLock=" + Read(gi, "m_LockedInContainer"));
            if (!(Read(gi, "m_InPlayerInventory")is false) || !(Read(gi, "m_BeenInPlayerInventory")is true) || Read(gi, "m_LockedInContainer")is true)
                continue;
            if (!(Read(Read(gi, "gameObject"), "activeInHierarchy")is true))
                continue;
            found++;
            Log("World spear at " + Read(Read(gi, "transform"), "position"));
            Renderers(gi, true);
        }

        Log("Active gear=" + len + " dropped spears=" + found);
    }
}
