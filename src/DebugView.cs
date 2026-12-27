#if DEBUG_VIEW
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Temporary in-game verification helper (compiled only with /define:DEBUG_VIEW).
    /// Commands via debug_cmd.txt next to the plugin DLL:
    ///   skip   - deactivate HappyBaldi intro and invoke ec.SpawnNPCs()
    ///   normal - force FoundNotebooks=0 and pin Baldi in front of the player (idle)
    ///   chase  - force FoundNotebooks=2 and pin Baldi in front of the player (oscillating = moving)
    ///   none   - release Baldi
    /// </summary>
    public sealed class DebugView : MonoBehaviour
    {
        private float _pollTimer;
        private string _cmd = "";
        private string _cmdPath;
        private float _logTimer;
        private float _diagTimer;
        private bool _camsLogged;
        private Sprite _ctestSprite;
        private Sprite _ctestVanilla;
        private string _ctestDone;

        private float _spdTrackUntil;
        private Vector3 _spdTrackLastPos;
        private float _spdDist;
        private float _spdStart;
        private float _spdNextLog;

        private sealed class AudioMonState
        {
            public AudioSource Src;
            public bool WasPlaying;
            public float Peak;
            public double SumSq;
            public int Frames;
            public float Start;
            public string Label;
        }
        private readonly AudioMonState _introMon = new AudioMonState { Label = "intro" };
        private readonly AudioMonState _exitMon = new AudioMonState { Label = "exit" };
        private readonly AudioMonState _happyMon = new AudioMonState { Label = "happy" };
        private readonly AudioMonState _coreMon = new AudioMonState { Label = "core" };
        private readonly AudioMonState _cueMon = new AudioMonState { Label = "cue" };
        private readonly List<AudioMonState> _doorMons = new List<AudioMonState>();

        private void Start()
        {
            _cmdPath = Path.Combine(Path.GetDirectoryName(typeof(GeneticsPlusPlugin).Assembly.Location), "debug_cmd.txt");
        }

        private void PollCommands()
        {
            _pollTimer += Time.unscaledDeltaTime;
            if (_pollTimer <= 0.25f) return;
            _pollTimer = 0f;
            string cmd = File.Exists(_cmdPath) ? File.ReadAllText(_cmdPath).Trim() : "";
            if (cmd == _cmd) return;
            _cmd = cmd;
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] command: '" + cmd + "'");
            if (cmd == "chase" || cmd == "normal")
            {
                BaseGameManager gm = BaseGameManager.Instance;
                if (gm != null)
                {
                    FieldInfo fi = typeof(BaseGameManager).GetField("foundNotebooks", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (fi != null)
                    {
                        fi.SetValue(gm, cmd == "chase" ? 2 : 0);
                        GeneticsPlusPlugin.Log.LogInfo("[DebugView] foundNotebooks set via " + cmd);
                    }
                }
            }
            else if (cmd == "skip")
            {
                SkipIntro();
            }
            else if (cmd == "vanilla")
            {
                foreach (BaldiStateController bc in UnityEngine.Object.FindObjectsOfType<BaldiStateController>())
                    bc.enabled = false;
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] BaldiStateController disabled (vanilla test)");
            }
            else if (cmd.StartsWith("uidump"))
            {
                UiDump();
            }
            else if (cmd == "btndump")
            {
                BtnDump();
            }
            else if (cmd == "bsodadump")
            {
                BsodaDump();
            }
            else if (cmd == "givebsoda")
            {
                GiveBsoda();
            }
            else if (cmd == "givezesty")
            {
                GiveZesty();
            }
            else if (cmd == "giveboots")
            {
                GiveBoots();
            }
            else if (cmd == "bootsdump")
            {
                BootsDump();
            }
            else if (cmd == "usebsoda")
            {
                CoreGameManager ucgm = CoreGameManager.Instance;
                PlayerManager upm = ucgm != null ? ucgm.GetPlayer(0) : null;
                if (upm != null && upm.itm != null) { upm.itm.UseItem(); GeneticsPlusPlugin.Log.LogInfo("[DebugView] usebsoda: UseItem called"); }
            }
            else if (cmd == "savetex")
            {
                SaveBsodaTextures();
            }
            else if (cmd == "droppickup")
            {
                DropPickup();
            }
            else if (cmd == "sodadump")
            {
                SodaDump();
            }
            else if (cmd == "bringsoda")
            {
                BringSoda(false);
            }
            else if (cmd == "bringsoda2")
            {
                BringSoda(true);
            }
            else if (cmd == "sodaout")
            {
                SodaOut();
            }
            else if (cmd == "matdump")
            {
                MatDump();
            }
            else if (cmd == "savestam")
            {
                SaveStaminometer();
            }
            else if (cmd == "authmode")
            {
                PlayerFileManager pfm = PlayerFileManager.Instance;
                if (pfm != null) { pfm.authenticMode = true; GeneticsPlusPlugin.Log.LogInfo("[DebugView] authenticMode set to true"); }
            }
            else if (cmd == "authoff")
            {
                PlayerFileManager pfm = PlayerFileManager.Instance;
                if (pfm != null) { pfm.authenticMode = false; pfm.Save(); GeneticsPlusPlugin.Log.LogInfo("[DebugView] authenticMode set to false and saved"); }
            }
            else if (cmd == "saveauth")
            {
                string adir = Path.GetDirectoryName(_cmdPath);
                var asb = new StringBuilder();
                foreach (Sprite s in Resources.FindObjectsOfTypeAll<Sprite>())
                {
                    if (s == null || !s.name.StartsWith("Authentic")) continue;
                    asb.AppendLine(DumpSprite(s));
                    if (s.texture != null) SaveSpritePng(s, Path.Combine(adir, "auth_spr_" + s.name + ".png"));
                }
                File.WriteAllText(Path.Combine(adir, "auth_info.txt"), asb.ToString());
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] saveauth written");
            }
            else if (cmd.StartsWith("camdump"))
            {
                CamDump(cmd);
            }
            else if (cmd == "camtree")
            {
                CamTree();
            }
            else if (cmd.StartsWith("camoff"))
            {
                CamOff(cmd);
            }
            else if (cmd == "posterdump")
            {
                PosterDump();
            }
            else if (cmd == "whatinfo")
            {
                WhatInfo();
            }
            else if (cmd == "menudump")
            {
                MenuDump();
            }
            else if (cmd == "greetsave")
            {
                GreetSave();
            }
            else if (cmd == "storydump")
            {
                StoryDump();
            }
            else if (cmd.StartsWith("goposter"))
            {
                GoPoster(cmd);
            }
            else if (cmd == "die")
            {
                Die();
            }
            else if (cmd == "nbdump")
            {
                NbDump();
            }
            else if (cmd.StartsWith("nbview"))
            {
                NbView(cmd);
            }
            else if (cmd == "nbclick")
            {
                NbClick();
            }
            else if (cmd == "nbstate")
            {
                NbState();
            }
            else if (cmd == "jrstart")
            {
                JumpRopeStart();
            }
            else if (cmd == "jrstate")
            {
                JumpRopeState();
            }
            else if (cmd == "keysdump")
            {
                KeysDump();
            }
            else if (cmd == "lbstate")
            {
                LookBackState();
            }
            else if (cmd == "spd")
            {
                SpeedDump();
            }
            else if (cmd == "spdtrack")
            {
                BeginSpdTrack();
            }
            else if (cmd == "lightd")
            {
                LightDiag();
            }
            else if (cmd == "shaddump")
            {
                ShaderDump();
            }
            else if (cmd.StartsWith("elvclose"))
            {
                string[] ep = cmd.Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                int en = 3;
                if (ep.Length >= 2) int.TryParse(ep[1], out en);
                ClassicGameManager cgmC = BaseGameManager.Instance as ClassicGameManager;
                if (cgmC != null && cgmC.Ec != null && cgmC.Ec.elevators != null && cgmC.Ec.elevators.Count > 0)
                {
                    FieldInfo ecf = typeof(BaseGameManager).GetField("elevatorsClosed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (ecf != null) ecf.SetValue(cgmC, en);
                    MethodInfo mi = typeof(ClassicGameManager).GetMethod("ElevatorClosed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (mi != null)
                    {
                        mi.Invoke(cgmC, new object[] { cgmC.Ec.elevators[0] });
                        GeneticsPlusPlugin.Log.LogInfo("[DebugView] elvclose: invoked ClassicGameManager.ElevatorClosed with elevatorsClosed=" + en);
                    }
                }
            }
            else if (cmd.StartsWith("nbset "))
            {
                BaseGameManager gm = BaseGameManager.Instance;
                int val;
                if (gm != null && int.TryParse(cmd.Substring(6).Trim(), out val))
                {
                    FieldInfo fi = typeof(BaseGameManager).GetField("foundNotebooks", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (fi != null) { fi.SetValue(gm, val); GeneticsPlusPlugin.Log.LogInfo("[DebugView] foundNotebooks set to " + val); }
                }
            }
            else if (cmd.StartsWith("darkcfg"))
            {
                DarkCfg(cmd);
            }
            else if (cmd.StartsWith("look "))
            {
                float deg;
                CoreGameManager cgm = CoreGameManager.Instance;
                PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
                if (pm != null && float.TryParse(cmd.Substring(5).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out deg))
                {
                    pm.transform.rotation = Quaternion.Euler(0f, deg, 0f);
                    GeneticsPlusPlugin.Log.LogInfo("[DebugView] look: player yaw set to " + deg + " fwd=" + pm.transform.forward);
                }
            }
            else if (cmd == "hbgo")
            {
                HappyBaldi hb = UnityEngine.Object.FindObjectOfType<HappyBaldi>();
                if (hb == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] hbgo: no HappyBaldi"); return; }
                MethodInfo am = typeof(HappyBaldi).GetMethod("Activate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (am == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] hbgo: no Activate"); return; }
                am.Invoke(hb, null);
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] hbgo: HappyBaldi.Activate invoked");
            }
            else if (cmd.StartsWith("ctest"))
            {
                foreach (BaldiStateController bc in UnityEngine.Object.FindObjectsOfType<BaldiStateController>())
                    bc.enabled = false;
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] ctest: controller disabled, variant=" + (cmd.Length > 5 ? cmd.Substring(5) : ""));
            }
        }

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            while (t != null) { parts.Add(t.name); t = t.parent; }
            parts.Reverse();
            return string.Join("/", parts.ToArray());
        }

        private static void WalkUi(Transform t, int depth, StringBuilder sb)
        {
            if (depth > 12) return;
            var comps = new List<string>();
            UnityEngine.UI.Image img = t.GetComponent<UnityEngine.UI.Image>();
            if (img != null) comps.Add("Image(sprite=" + (img.sprite != null ? img.sprite.name : "null") + ",tex=" + (img.sprite != null && img.sprite.texture != null ? img.sprite.texture.name : "null") + ",color=" + img.color + ",type=" + img.type + ",mat=" + (img.material != null ? img.material.name : "null") + ",raycast=" + img.raycastTarget + ",enabled=" + img.enabled + ")");
            UnityEngine.UI.RawImage raw = t.GetComponent<UnityEngine.UI.RawImage>();
            if (raw != null) comps.Add("RawImage(tex=" + (raw.texture != null ? raw.texture.name : "null") + ",color=" + raw.color + ",enabled=" + raw.enabled + ")");
            TMPro.TMP_Text tmp = t.GetComponent<TMPro.TMP_Text>();
            if (tmp != null) comps.Add("TMP(text=\"" + (tmp.text ?? "").Replace("\n", "\\n") + "\",color=" + tmp.color + ",font=" + (tmp.font != null ? tmp.font.name : "null") + ",size=" + tmp.fontSize + ",enabled=" + tmp.enabled + ")");
            UnityEngine.UI.Text txt = t.GetComponent<UnityEngine.UI.Text>();
            if (txt != null) comps.Add("Text(text=\"" + (txt.text ?? "").Replace("\n", "\\n") + "\",color=" + txt.color + ")");
            if (t.GetComponent<UnityEngine.UI.Button>() != null) comps.Add("Button");
            if (t.GetComponent<MenuButton>() != null) comps.Add("MenuButton");
            StandardMenuButton smb = t.GetComponent<StandardMenuButton>();
            if (smb != null) comps.Add("SMB(unhigh=" + (smb.unhighlightedSprite != null ? smb.unhighlightedSprite.name : "null") + ",high=" + (smb.highlightedSprite != null ? smb.highlightedSprite.name : "null") + ",held=" + (smb.heldSprite != null ? smb.heldSprite.name : "null") + ",swapOnHigh=" + smb.swapOnHigh + ",image=" + (smb.image != null ? smb.image.name : "null") + ")");
            string rect = "";
            RectTransform rt = t as RectTransform;
            if (rt != null)
            {
                Vector3[] corners = new Vector3[4];
                rt.GetWorldCorners(corners);
                rect = " rect[size=" + rt.rect.size + " world=(" + corners[0].x + "," + corners[0].y + ")-(" + corners[2].x + "," + corners[2].y + ") pivot=" + rt.pivot + "]";
            }
            sb.AppendLine(new string(' ', depth * 2) + t.name + (t.gameObject.activeSelf ? "" : " [inactive]") + (comps.Count > 0 ? " :: " + string.Join("; ", comps.ToArray()) : "") + rect);
            for (int i = 0; i < t.childCount; i++) WalkUi(t.GetChild(i), depth + 1, sb);
        }

        private void UiDump()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Canvas hierarchy ===");
            foreach (Canvas c in UnityEngine.Object.FindObjectsOfType<Canvas>(true))
            {
                sb.AppendLine("CANVAS " + PathOf(c.transform) + " active=" + c.gameObject.activeInHierarchy + " enabled=" + c.enabled + " mode=" + c.renderMode);
                WalkUi(c.transform, 0, sb);
            }
            sb.AppendLine("=== SpriteRenderers ===");
            foreach (SpriteRenderer sr in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>(true))
            {
                sb.AppendLine(PathOf(sr.transform) + " active=" + sr.gameObject.activeInHierarchy + " enabled=" + sr.enabled + " sprite=" + (sr.sprite != null ? sr.sprite.name : "null"));
            }
            string outPath = Path.Combine(Path.GetDirectoryName(_cmdPath), "uidump.txt");
            File.WriteAllText(outPath, sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] uidump written: " + outPath + " (" + sb.Length + " chars)");
        }

        private float _traceTimer;
        private string _lastCanvasSig = "";
        private string _lastTitleSprite = "";

        private void TraceCanvasState()
        {
            _traceTimer += Time.unscaledDeltaTime;
            if (_traceTimer <= 0.05f) return;
            _traceTimer = 0f;

            var names = new List<string>();
            string titleSprite = "none";
            foreach (Canvas c in UnityEngine.Object.FindObjectsOfType<Canvas>())
            {
                names.Add(c.name);
                if (c.name == "Title")
                {
                    Transform t = c.transform.Find("Image");
                    UnityEngine.UI.Image img = t != null ? t.GetComponent<UnityEngine.UI.Image>() : null;
                    titleSprite = img != null && img.sprite != null ? img.sprite.name : "null";
                }
            }
            string sig = string.Join(",", names.ToArray());
            if (sig != _lastCanvasSig)
            {
                _lastCanvasSig = sig;
                GeneticsPlusPlugin.Log.LogInfo("[Trace] t=" + Time.unscaledTime.ToString("F2") + " activeCanvases=[" + sig + "] titleSprite=" + titleSprite);
            }
            if (titleSprite != _lastTitleSprite)
            {
                _lastTitleSprite = titleSprite;
                GeneticsPlusPlugin.Log.LogInfo("[Trace] t=" + Time.unscaledTime.ToString("F2") + " titleImage.sprite=" + titleSprite);
            }
        }

        private static string DumpSprite(Sprite s)
        {
            if (s == null) return "null";
            Texture t = s.texture;
            return s.name + "[tex=" + (t != null ? t.name + " " + t.width + "x" + t.height : "null") + " rect=" + s.rect + " pivot=" + s.pivot + " ppu=" + s.pixelsPerUnit + " bounds=" + s.bounds.size + "]";
        }

        private void BtnDump()
        {
            var sb = new StringBuilder();
            foreach (Canvas c in UnityEngine.Object.FindObjectsOfType<Canvas>())
            {
                if (c.name != "Title") continue;
                for (int i = 0; i < c.transform.childCount; i++)
                {
                    Transform ch = c.transform.GetChild(i);
                    sb.AppendLine("== " + ch.name);
                    foreach (Component comp in ch.GetComponents<Component>())
                        sb.AppendLine("   comp: " + comp.GetType().FullName);
                    UnityEngine.UI.Image img = ch.GetComponent<UnityEngine.UI.Image>();
                    if (img != null) sb.AppendLine("   image.sprite=" + DumpSprite(img.sprite) + " color=" + img.color + " preserveAspect=" + img.preserveAspect + " type=" + img.type);
                    StandardMenuButton smb = ch.GetComponent<StandardMenuButton>();
                    if (smb != null)
                    {
                        sb.AppendLine("   SMB swapOnHigh=" + smb.swapOnHigh + " swapOnHold=" + smb.swapOnHold + " animateOnHigh=" + smb.animateOnHigh + " eventOnHigh=" + smb.eventOnHigh + " transitionOnPress=" + smb.transitionOnPress + " image=" + (smb.image != null ? smb.image.name : "null"));
                        sb.AppendLine("   unhighlighted=" + DumpSprite(smb.unhighlightedSprite));
                        sb.AppendLine("   highlighted=" + DumpSprite(smb.highlightedSprite));
                        sb.AppendLine("   held=" + DumpSprite(smb.heldSprite));
                    }
                    else if (ch.GetComponent<MenuButton>() != null) sb.AppendLine("   MenuButton only (no StandardMenuButton)");
                }
            }
            string outPath = Path.Combine(Path.GetDirectoryName(_cmdPath), "btndump.txt");
            File.WriteAllText(outPath, sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] btndump written: " + outPath);
        }

        private void BsodaDump()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== ItemObjects ===");
            foreach (ItemObject io in Resources.FindObjectsOfTypeAll<ItemObject>())
            {
                if (io == null) continue;
                sb.AppendLine("ItemObject " + io.name + " type=" + io.itemType + " nameKey=" + io.nameKey + " small=" + DumpSprite(io.itemSpriteSmall) + " large=" + DumpSprite(io.itemSpriteLarge) + " item=" + (io.item != null ? io.item.name + " (" + io.item.GetType().Name + ")" : "null"));
                Item it = io.item;
                if (it == null) continue;
                sb.AppendLine("   itemGO activeSelf=" + it.gameObject.activeSelf + " layer=" + it.gameObject.layer + " pos=" + it.transform.position + " scale=" + it.transform.lossyScale);
                foreach (SpriteRenderer sr in it.GetComponentsInChildren<SpriteRenderer>(true))
                    sb.AppendLine("   SR path=" + PathOf(sr.transform) + " sprite=" + DumpSprite(sr.sprite) + " color=" + sr.color + " enabled=" + sr.enabled + " sortLayer=" + sr.sortingLayerName + " order=" + sr.sortingOrder + " mat=" + (sr.sharedMaterial != null ? sr.sharedMaterial.name + " / " + (sr.sharedMaterial.shader != null ? sr.sharedMaterial.shader.name : "?") : "null"));
                foreach (Renderer r in it.GetComponentsInChildren<Renderer>(true))
                    if (!(r is SpriteRenderer)) sb.AppendLine("   RENDERER " + PathOf(r.transform) + " " + r.GetType().Name + " mat=" + (r.sharedMaterial != null ? r.sharedMaterial.name : "null"));
                foreach (Component comp in it.GetComponentsInChildren<Component>(true))
                    if (!(comp is Transform) && !(comp is SpriteRenderer)) sb.AppendLine("   comp " + PathOf(comp.transform) + " : " + comp.GetType().Name);
            }

            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            if (pm != null && pm.itm != null)
            {
                sb.AppendLine("=== Player inventory ===");
                for (int i = 0; i < pm.itm.items.Length; i++)
                {
                    ItemObject io = pm.itm.items[i];
                    sb.AppendLine("slot " + i + " = " + (io != null ? io.name + " type=" + io.itemType + " nameKey=" + io.nameKey : "null"));
                }
                HudManager hud = cgm.GetHud(pm.playerNumber);
                if (hud != null)
                {
                    var sprites = HarmonyReflection.GetField<UnityEngine.UI.Image[]>(hud, "itemSprites");
                    if (sprites != null)
                        for (int i = 0; i < sprites.Length; i++)
                            sb.AppendLine("hud itemSprite[" + i + "] = " + (sprites[i] != null ? (sprites[i].sprite != null ? sprites[i].sprite.name : "null") + " enabled=" + sprites[i].enabled : "null-image"));
                    var bgs = HarmonyReflection.GetField<UnityEngine.UI.RawImage[]>(hud, "itemBackgrounds");
                    if (bgs != null)
                        for (int i = 0; i < bgs.Length; i++)
                            sb.AppendLine("hud itemBackground[" + i + "] = " + (bgs[i] != null ? bgs[i].name + " tex=" + (bgs[i].texture != null ? bgs[i].texture.name : "null") + " color=" + bgs[i].color : "null"));
                }
            }
            string outPath = Path.Combine(Path.GetDirectoryName(_cmdPath), "bsodadump.txt");
            File.WriteAllText(outPath, sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] bsodadump written: " + outPath);
        }

        private static void SaveTexturePng(Texture src, string path)
        {
            if (src == null) return;
            int w = src.width, h = src.height;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            copy.Apply(false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, copy.EncodeToPNG());
            UnityEngine.Object.Destroy(copy);
        }

        private static void SaveSpritePng(Sprite s, string path)
        {
            if (s == null || s.texture == null) return;
            SaveTexturePng(s.texture, path);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] saved sprite png: " + path);
        }

        private void MatDump()
        {
            var sb = new StringBuilder();
            foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (m == null) continue;
                if (m.name != "BSODAMachine" && m.name != "BSODAMachine_Out") continue;
                Shader sh = m.shader;
                sb.AppendLine("MAT " + m.name + " shader=" + (sh != null ? sh.name : "null"));
                if (sh != null)
                {
                    int n = sh.GetPropertyCount();
                    for (int i = 0; i < n; i++)
                    {
                        string pn = sh.GetPropertyName(i);
                        try { Texture t = m.GetTexture(pn); if (t != null) sb.AppendLine("   tex " + pn + " = " + t.name + " " + t.width + "x" + t.height); } catch { }
                    }
                }
                sb.AppendLine("   mainTexture=" + (m.mainTexture != null ? m.mainTexture.name : "null"));
            }
            SodaMachine sm = UnityEngine.Object.FindObjectOfType<SodaMachine>();
            if (sm != null)
            {
                MeshFilter mf = sm.GetComponentInChildren<MeshFilter>();
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                if (mesh != null)
                {
                    sb.AppendLine("MESH " + mesh.name + " verts=" + mesh.vertexCount + " subMeshes=" + mesh.subMeshCount + " bounds=" + mesh.bounds + " localScale=" + sm.transform.localScale);
                    Vector3[] vs = mesh.vertices; Vector3[] ns = mesh.normals; Vector2[] uvs = mesh.uv;
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        int[] tris = mesh.GetTriangles(s);
                        var used = new HashSet<int>(); foreach (int t in tris) used.Add(t);
                        sb.AppendLine(" submesh " + s + " tris=" + tris.Length / 3 + " verts=" + used.Count);
                        foreach (int vi in used)
                            sb.AppendLine("   v" + vi + " pos=" + vs[vi] + " uv=" + (uvs != null && vi < uvs.Length ? uvs[vi].ToString() : "?") + " n=" + (ns != null && vi < ns.Length ? ns[vi].ToString() : "?"));
                    }
                }
            }
            string outPath = Path.Combine(Path.GetDirectoryName(_cmdPath), "matdump.txt");
            File.WriteAllText(outPath, sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] matdump written");
        }

        private SodaMachine _sodaMachine;

        private static string PathOfCam(Transform t)
        {
            string s = t.name;
            while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        private void CamTree()
        {
            GameCamera gc = CoreGameManager.Instance != null ? CoreGameManager.Instance.GetCamera(0) : null;
            if (gc == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] camtree: no GameCamera"); return; }
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] camtree: GameCamera on '" + gc.name + "' path=" + PathOfCam(gc.transform) + " pos=" + gc.transform.position.ToString("F2") + " rot=" + gc.transform.eulerAngles.ToString("F1"));
            foreach (Transform t in gc.GetComponentsInChildren<Transform>(true))
            {
                Camera c = t.GetComponent<Camera>();
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] camtree:  child '" + t.name + "' path=" + PathOfCam(t) + " localPos=" + t.localPosition.ToString("F2") + " localRot=" + t.localEulerAngles.ToString("F1") + " worldPos=" + t.position.ToString("F2")
                    + (c != null ? " CAMERA enabled=" + c.enabled + " depth=" + c.depth + " fov=" + c.fieldOfView + " target=" + (c.targetTexture != null ? c.targetTexture.name : "none") + " mask=0x" + c.cullingMask.ToString("X") : ""));
            }
            foreach (Camera c in Camera.allCameras)
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] camtree: allCam '" + c.name + "' path=" + PathOfCam(c.transform) + " depth=" + c.depth + " enabled=" + c.enabled + " pos=" + c.transform.position.ToString("F2") + " fwd=" + c.transform.forward.ToString("F2") + " target=" + (c.targetTexture != null ? c.targetTexture.name : "none"));
        }

        private void CamOff(string cmd)
        {
            string[] parts = cmd.Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            float dx = 0f, dy = 0f, dz = 0f;
            if (parts.Length >= 4)
            {
                float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dx);
                float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dy);
                float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dz);
            }
            GameCamera gc = CoreGameManager.Instance != null ? CoreGameManager.Instance.GetCamera(0) : null;
            if (gc == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] camoff: no GameCamera"); return; }
            Camera view = HarmonyReflection.GetField<Camera>(gc, "camCom");
            if (view == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] camoff: no camCom"); return; }
            view.transform.localPosition = new Vector3(dx, dy, dz);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] camoff: camCom localPos set to " + view.transform.localPosition.ToString("F2") + " worldPos=" + view.transform.position.ToString("F2") + " parent=" + (view.transform.parent != null ? view.transform.parent.name : "null"));
        }

        private void CamDump(string tag)
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            if (pm == null) { GeneticsPlusPlugin.Log.LogInfo("[DebugView] " + tag + ": no player"); return; }
            Camera cam = pm.GetComponentInChildren<Camera>(true);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] " + tag + ": playerPos=" + pm.transform.position.ToString("F2") + " playerRot=" + pm.transform.eulerAngles.ToString("F1") + " playerFwd=" + pm.transform.forward.ToString("F2")
                + (cam != null ? " camPos=" + cam.transform.position.ToString("F2") + " camRot=" + cam.transform.eulerAngles.ToString("F1") + " camFov=" + cam.fieldOfView.ToString("F1") : " cam=null")
                + (_sodaMachine != null ? " tracked=" + _sodaMachine.transform.position.ToString("F2") + " rot=" + _sodaMachine.transform.eulerAngles.ToString("F1") + " scale=" + _sodaMachine.transform.localScale.ToString("F2") : " tracked=null"));
            foreach (SodaMachine sm in UnityEngine.Object.FindObjectsOfType<SodaMachine>())
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] " + tag + " machine: " + sm.name + " pos=" + sm.transform.position.ToString("F2") + " rot=" + sm.transform.eulerAngles.ToString("F1") + " scale=" + sm.transform.lossyScale.ToString("F2") + " path=" + PathOf(sm.transform));
        }

        private void BringSoda(bool flip)
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            if (pm == null) return;
            SodaMachine sm = null;
            foreach (SodaMachine m in UnityEngine.Object.FindObjectsOfType<SodaMachine>())
            {
                MeshRenderer mr = m.GetComponentInChildren<MeshRenderer>(true);
                if (mr == null) continue;
                foreach (Material mat in mr.sharedMaterials)
                    if (mat != null && mat.name == "BSODAMachine") { sm = m; break; }
                if (sm != null) break;
            }
            if (sm == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] bringsoda: no BSODA machine"); return; }
            _sodaMachine = sm;
            Vector3 f = pm.transform.forward; f.y = 0; if (f.sqrMagnitude < 0.001f) f = Vector3.forward; f.Normalize();
            Vector3 pos = pm.transform.position + f * 7.0f;
            pos.y = sm.transform.position.y;
            sm.transform.position = pos;
            sm.transform.rotation = pm.transform.rotation;
            if (flip) sm.transform.rotation = sm.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] bringsoda: moved " + sm.name + " (" + PathOf(sm.transform) + ") to " + pos.ToString("F2") + " rot=" + sm.transform.eulerAngles.ToString("F1") + " flip=" + flip
                + " playerPos=" + pm.transform.position.ToString("F2") + " playerFwd=" + pm.transform.forward.ToString("F2") + " playerRot=" + pm.transform.eulerAngles.ToString("F1"));
        }

        private void SodaOut()
        {
            if (_sodaMachine == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] sodaout: no tracked machine"); return; }
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            BaseGameManager bgm = BaseGameManager.Instance;
            if (pm == null || bgm == null) return;
            MethodInfo mi = typeof(SodaMachine).GetMethod("InsertItem", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (mi == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] sodaout: InsertItem not found"); return; }
            mi.Invoke(_sodaMachine, new object[] { pm, bgm.Ec });
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] sodaout: InsertItem invoked");
        }

        private void SodaDump()
        {
            var sb = new StringBuilder();
            string dir = Path.GetDirectoryName(_cmdPath);
            SodaMachine[] machines = UnityEngine.Object.FindObjectsOfType<SodaMachine>();
            sb.AppendLine("=== SodaMachines: " + machines.Length + " ===");
            int idx = 0;
            foreach (SodaMachine sm in machines)
            {
                sb.AppendLine("--- machine " + idx + " name=" + sm.name + " pos=" + sm.transform.position + " rot=" + sm.transform.eulerAngles + " active=" + sm.gameObject.activeInHierarchy + " path=" + PathOf(sm.transform));
                foreach (Transform child in sm.GetComponentsInChildren<Transform>(true))
                    sb.AppendLine("   child: " + PathOf(child) + " localPos=" + child.localPosition + " localScale=" + child.localScale + " localRot=" + child.localEulerAngles);
                foreach (Renderer r in sm.GetComponentsInChildren<Renderer>(true))
                    sb.AppendLine("   renderer: " + PathOf(r.transform) + " type=" + r.GetType().Name + " enabled=" + r.enabled + " bounds=" + r.bounds.size);
                MeshRenderer mr = sm.GetComponentInChildren<MeshRenderer>(true);
                FieldInfo mrField = typeof(SodaMachine).GetField("meshRenderer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (mrField != null) { MeshRenderer fm = mrField.GetValue(sm) as MeshRenderer; if (fm != null) mr = fm; }
                if (mr != null)
                {
                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    Mesh mesh = mf != null ? mf.sharedMesh : null;
                    sb.AppendLine("   meshRenderer=" + mr.name + " mesh=" + (mesh != null ? mesh.name + " verts=" + mesh.vertexCount + " subMeshes=" + mesh.subMeshCount + " bounds=" + mesh.bounds.size : "null") + " matCount=" + mr.sharedMaterials.Length);
                    Material[] mats = mr.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material m = mats[i];
                        if (m == null) { sb.AppendLine("   mat[" + i + "] = null"); continue; }
                        Texture tex = m.HasProperty("_MainTex") ? m.mainTexture : null;
                        sb.AppendLine("   mat[" + i + "] = " + m.name + " shader=" + (m.shader != null ? m.shader.name : "null") + " mainTex=" + (tex != null ? tex.name + " " + tex.width + "x" + tex.height + " " + tex.GetType().Name : "null"));
                        if (tex != null) SaveTexturePng(tex, Path.Combine(dir, "soda_m" + idx + "_" + i + "_" + tex.name + ".png"));
                    }
                }
                FieldInfo oosField = typeof(SodaMachine).GetField("outOfStockMat", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Material oos = oosField != null ? oosField.GetValue(sm) as Material : null;
                if (oos != null)
                {
                    Texture tex = oos.HasProperty("_MainTex") ? oos.mainTexture : null;
                    sb.AppendLine("   outOfStockMat = " + oos.name + " shader=" + (oos.shader != null ? oos.shader.name : "null") + " mainTex=" + (tex != null ? tex.name + " " + tex.width + "x" + tex.height : "null"));
                    if (tex != null) SaveTexturePng(tex, Path.Combine(dir, "soda_oos_" + tex.name + ".png"));
                }
                idx++;
                if (idx >= 3) break;
            }
            File.WriteAllText(Path.Combine(dir, "sodadump.txt"), sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] sodadump written");
        }

        private void PosterDump()
        {
            string dir = Path.GetDirectoryName(_cmdPath);
            var sb = new StringBuilder();
            sb.AppendLine("=== PosterObjects ===");
            foreach (PosterObject po in Resources.FindObjectsOfTypeAll<PosterObject>())
            {
                if (po == null) continue;
                sb.AppendLine("PosterObject name='" + po.name + "' baseTexture=" + (po.baseTexture != null ? po.baseTexture.name + " " + po.baseTexture.width + "x" + po.baseTexture.height : "null")
                    + " textData=" + (po.textData != null ? po.textData.Length : 0) + " multi=" + (po.multiPosterArray != null ? po.multiPosterArray.Length : 0) + " useLocal=" + po.useLocalVersion);
                if (po.baseTexture != null) SaveTexturePng(po.baseTexture, Path.Combine(dir, "po_base_" + SafeName(po.name) + ".png"));
                if (po.textData != null)
                    foreach (PosterTextData td in po.textData)
                        if (td != null) sb.AppendLine("   td key='" + td.textKey + "' pos=" + td.position.x + "," + td.position.z + " size=" + td.size.x + "," + td.size.z + " font=" + (td.font != null ? td.font.name : "null") + " fontSize=" + td.fontSize + " color=" + td.color + " style=" + td.style + " align=" + td.alignment);
                if (po.multiPosterArray != null)
                    foreach (PosterObject sub in po.multiPosterArray) sb.AppendLine("   sub=" + (sub != null ? sub.name : "null"));
            }
            sb.AppendLine("=== Tiles with posters ===");
            foreach (TileController tc in Resources.FindObjectsOfTypeAll<TileController>())
            {
                if (tc == null || !HarmonyReflection.GetField<bool>(tc, "hasPoster")) continue;
                MeshRenderer mr = tc.mesh;
                if (mr == null) continue;
                MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                mr.GetPropertyBlock(mpb);
                string matName = mr.sharedMaterial != null ? mr.sharedMaterial.name + "/" + (mr.sharedMaterial.shader != null ? mr.sharedMaterial.shader.name : "?") : "null";
                foreach (string prop in new[] { "_PosterN", "_PosterE", "_PosterS", "_PosterW" })
                {
                    Texture t = mpb.GetTexture(prop);
                    if (t == null) continue;
                    string saved = "";
                    if (t.name != "Transparent")
                    {
                        saved = "poster_t_" + tc.position.x + "_" + tc.position.z + "_" + prop.Substring(6) + ".png";
                        SaveTexturePng(t, Path.Combine(dir, saved));
                    }
                    sb.AppendLine("tile '" + tc.name + "' tilePos=" + tc.position.x + "," + tc.position.z + " world=" + tc.transform.position.ToString("F2") + " rot=" + tc.transform.eulerAngles.ToString("F0") + " prop=" + prop + " tex='" + t.name + "' " + t.width + "x" + t.height + " saved='" + saved + "' mat=" + matName);
                }
            }
            sb.AppendLine("=== Destroyed/none");
            File.WriteAllText(Path.Combine(dir, "posterdump.txt"), sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] posterdump written");
        }

        private void WhatInfo()
        {
            var sb = new StringBuilder();
            BaseGameManager gm = BaseGameManager.Instance;
            EnvironmentController ec = gm != null ? gm.Ec : null;
            if (ec != null)
            {
                sb.AppendLine("loadedPosters=" + (ec.loadedPosters != null ? ec.loadedPosters.Count : -1) + " posterTextures=" + (ec.posterTextures != null ? ec.posterTextures.Count : -1));
                if (ec.loadedPosters != null)
                    for (int i = 0; i < ec.loadedPosters.Count; i++)
                    {
                        PosterObject p = ec.loadedPosters[i];
                        Texture2D t = ec.posterTextures != null && i < ec.posterTextures.Count ? ec.posterTextures[i] : null;
                        sb.AppendLine("  poster[" + i + "]=" + (p != null ? p.name + " base=" + (p.baseTexture != null ? p.baseTexture.name : "null") : "null") + " tex=" + (t != null ? "'" + t.name + "' " + t.width + "x" + t.height + " filter=" + t.filterMode + " wrap=" + t.wrapMode : "null"));
                    }
            }
            foreach (TileController tc in Resources.FindObjectsOfTypeAll<TileController>())
            {
                if (tc == null || tc.mesh == null) continue;
                if (tc.position.x != 23 || tc.position.z != 9) continue;
                MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                tc.mesh.GetPropertyBlock(mpb);
                foreach (string prop in new[] { "_PosterN", "_PosterE", "_PosterS", "_PosterW" })
                {
                    Texture t = mpb.GetTexture(prop);
                    if (t == null) continue;
                    Texture2D t2 = t as Texture2D;
                    sb.AppendLine("tile 23,9 " + prop + " tex='" + t.name + "' " + t.width + "x" + t.height + " type=" + t.GetType().Name + (t2 != null ? " filter=" + t2.filterMode + " wrap=" + t2.wrapMode + " aniso=" + t2.anisoLevel : ""));
                }
            }
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(_cmdPath), "whatinfo.txt"), sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] whatinfo written");
        }

        private static void ClipStats(AudioClip clip, StringBuilder sb, string label)
        {
            if (clip == null) { sb.AppendLine(label + ": null"); return; }
            int samples = clip.samples, ch = clip.channels, freq = clip.frequency;
            float[] data = new float[samples * ch];
            bool ok = clip.GetData(data, 0);
            float peak = 0f; double sq = 0d;
            for (int i = 0; i < data.Length; i++) { float v = data[i]; float a = v < 0f ? -v : v; if (a > peak) peak = a; sq += v * v; }
            double rms = data.Length > 0 ? System.Math.Sqrt(sq / data.Length) : 0d;
            sb.AppendLine(label + ": '" + clip.name + "' ok=" + ok + " samples=" + samples + " ch=" + ch + " freq=" + freq + " len=" + clip.length.ToString("F3") + " peak=" + peak.ToString("F4") + " rms=" + rms.ToString("F5"));
            int win = System.Math.Max(1, (freq / 10) * ch);
            for (int start = 0; start < data.Length; start += win)
            {
                int end = System.Math.Min(start + win, data.Length);
                float wp = 0f; double wsq = 0d;
                for (int i = start; i < end; i++) { float v = data[i]; float a = v < 0f ? -v : v; if (a > wp) wp = a; wsq += v * v; }
                int n = end - start;
                double wrms = n > 0 ? System.Math.Sqrt(wsq / n) : 0d;
                sb.AppendLine("  t=" + ((double)start / ch / freq).ToString("F1") + "s peak=" + wp.ToString("F4") + " rms=" + wrms.ToString("F5"));
            }
        }

        private void GreetSave()
        {
            var sb = new StringBuilder();
            ClipStats(VoiceOverrides.MenuGreeting.CustomClip, sb, "custom-greeting");
            ClipStats(VoiceOverrides.MenuExit.CustomClip, sb, "custom-exit");
            ClipStats(VoiceOverrides.ClassicGreeting.CustomClip, sb, "custom-classic-greeting");
            ClipStats(VoiceOverrides.ClassicDoors.CustomClip, sb, "custom-doors");
            ClipStats(VoiceOverrides.Quarter.CustomClip, sb, "custom-quarter");
            ClipStats(VoiceOverrides.SecondNotebookCue.CustomClip, sb, "custom-second-notebook");
            ClipStats(VoiceOverrides.AllNotebooks.CustomClip, sb, "custom-all-notebooks");
            foreach (SoundObject so in Resources.FindObjectsOfTypeAll<SoundObject>())
            {
                if (so == null || so.soundClip == null) continue;
                if (so.name == "BAL_MenuIntro") ClipStats(so.soundClip, sb, "vanilla-greeting");
                else if (so.name == "BAL_ThanksForPlaying") ClipStats(so.soundClip, sb, "vanilla-exit");
                else if (so.name == "BAL_OhHi") ClipStats(so.soundClip, sb, "vanilla-classic-greeting");
                else if (so.name == "BAL_GetPrize1") ClipStats(so.soundClip, sb, "vanilla-quarter-first");
                else if (so.name == "BAL_Doors") ClipStats(so.soundClip, sb, "vanilla-doors");
                else if (so.name == "BAL_AllNotebooksNull") ClipStats(so.soundClip, sb, "vanilla-all-notebooks-null");
                else if (so.name == "BAL_AllNotebooksNorm") ClipStats(so.soundClip, sb, "vanilla-all-notebooks-norm");
            }
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(_cmdPath), "greetstat.txt"), sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] greetstat written");
        }

        private void StoryDump()
        {
            var sb = new StringBuilder();
            sb.AppendLine("scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            foreach (HappyBaldi hb in Resources.FindObjectsOfTypeAll<HappyBaldi>())
            {
                if (hb == null) continue;
                sb.AppendLine("HappyBaldi on '" + GoPath(hb.transform) + "' activeHier=" + hb.gameObject.activeInHierarchy);
                FieldInfo fi = typeof(HappyBaldi).GetField("audIntro", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                sb.AppendLine("  audIntro=" + SoInfo(fi != null ? fi.GetValue(hb) as SoundObject : null));
                FieldInfo fh = typeof(HappyBaldi).GetField("audHere", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                sb.AppendLine("  audHere=" + SoInfo(fh != null ? fh.GetValue(hb) as SoundObject : null));
                FieldInfo fc = typeof(HappyBaldi).GetField("audCountdown", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                SoundObject[] cd = fc != null ? fc.GetValue(hb) as SoundObject[] : null;
                sb.AppendLine("  audCountdown=" + (cd != null ? cd.Length : -1));
                if (cd != null) for (int i = 0; i < cd.Length; i++) sb.AppendLine("    [" + i + "] " + SoInfo(cd[i]));
                FieldInfo fam = typeof(HappyBaldi).GetField("audMan", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                AudioManager am = fam != null ? fam.GetValue(hb) as AudioManager : null;
                if (am != null) DumpAudioManager(sb, am, "  ");
            }
            foreach (ClassicSwingDoor d in Resources.FindObjectsOfTypeAll<ClassicSwingDoor>())
            {
                if (d == null || !d.gameObject.scene.IsValid()) continue;
                sb.AppendLine("ClassicSwingDoor on '" + GoPath(d.transform) + "' activeHier=" + d.gameObject.activeInHierarchy
                    + " door=" + (d.door != null ? d.door.name : "null")
                    + " audMan=" + (d.door != null && d.door.audMan != null ? "'" + GoPath(d.door.audMan.transform) + "'" : "null")
                    + " audYouNeed=" + SoInfo(d.audYouNeed));
            }
            foreach (ClassicGameManager gm in Resources.FindObjectsOfTypeAll<ClassicGameManager>())
            {
                if (gm == null) continue;
                sb.AppendLine("ClassicGameManager on '" + GoPath(gm.transform) + "' scene='" + gm.gameObject.scene.name + "'");
                foreach (string name in new[] { "audQuarter", "audAllNotebooks", "audAllNotebooksNorm" })
                {
                    FieldInfo fi = typeof(ClassicGameManager).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    object v = fi != null ? fi.GetValue(gm) : null;
                    SoundObject[] arr = v as SoundObject[];
                    if (arr != null)
                    {
                        sb.AppendLine("  " + name + "=" + arr.Length);
                        for (int i = 0; i < arr.Length; i++) sb.AppendLine("    [" + i + "] " + SoInfo(arr[i]));
                    }
                    else
                    {
                        sb.AppendLine("  " + name + "=" + SoInfo(v as SoundObject));
                    }
                }
                FieldInfo fq = typeof(ClassicGameManager).GetField("quarter", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Pickup q = fq != null ? fq.GetValue(gm) as Pickup : null;
                sb.AppendLine("  quarter=" + (q != null ? "'" + GoPath(q.transform) + "' active=" + q.gameObject.activeInHierarchy : "null"));
            }
            sb.AppendLine("=== SoundObjects matching OhHi/Prize/Quarter/Here/Count/Welcome ===");
            foreach (SoundObject s in Resources.FindObjectsOfTypeAll<SoundObject>())
            {
                if (s == null) continue;
                string n = s.name.ToLowerInvariant();
                string key = (s.soundKey ?? "").ToLowerInvariant();
                string clip = s.soundClip != null ? s.soundClip.name.ToLowerInvariant() : "";
                if (n.Contains("ohhi") || n.Contains("prize") || n.Contains("quarter") || n.Contains("here") || n.Contains("count") || n.Contains("welcome")
                    || key.Contains("ohhi") || key.Contains("getprize") || key.Contains("quarter") || clip.Contains("ohhi") || clip.Contains("prize") || clip.Contains("quarter"))
                    sb.AppendLine("* " + SoInfo(s));
            }
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(_cmdPath), "storyaudio.txt"), sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] storydump written");
        }

        private void ResetMon(AudioMonState st)
        {
            if (st.Src != null && st.WasPlaying)
                GeneticsPlusPlugin.Log.LogInfo("[MenuMon] " + st.Label + ": scene changed while AudioSource was playing");
            st.Src = null;
            st.WasPlaying = false;
        }

        private void MonitorSource(AudioMonState st)
        {
            if (st.Src == null) return;
            AudioSource src = st.Src;
            bool playing = src.isPlaying;
            if (playing && !st.WasPlaying)
            {
                GeneticsPlusPlugin.Log.LogInfo("[MenuMon] " + st.Label + ": playback started clip=" + ClipInfo(src.clip) + " t=" + Time.unscaledTime.ToString("F2"));
                st.Peak = 0f;
                st.SumSq = 0d;
                st.Frames = 0;
                st.Start = Time.unscaledTime;
            }
            if (playing)
            {
                float[] buf = new float[256];
                src.GetOutputData(buf, 0);
                for (int i = 0; i < buf.Length; i++)
                {
                    float v = buf[i];
                    float a = v < 0f ? -v : v;
                    if (a > st.Peak) st.Peak = a;
                    st.SumSq += v * v;
                }
                st.Frames += buf.Length;
            }
            if (!playing && st.WasPlaying)
            {
                double rms = st.Frames > 0 ? System.Math.Sqrt(st.SumSq / st.Frames) : 0d;
                GeneticsPlusPlugin.Log.LogInfo("[MenuMon] " + st.Label + ": playback stopped after " + (Time.unscaledTime - st.Start).ToString("F2") + "s: clip=" + ClipInfo(src.clip) + " peak=" + st.Peak.ToString("F3") + " rms=" + rms.ToString("F4") + " outputSamples=" + st.Frames);
            }
            st.WasPlaying = playing;
        }

        private void MonitorIntroAudio()
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (scene == "MainMenu")
            {
                MainMenu mm = null;
                foreach (MainMenu m in Resources.FindObjectsOfTypeAll<MainMenu>())
                {
                    if (m != null && m.introSounds != null) { mm = m; break; }
                }
                if (mm == null) return;
                if (_introMon.Src == null)
                {
                    AudioManager am = mm.introSounds.GetComponent<AudioManager>();
                    if (am != null && am.audioDevice != null)
                    {
                        _introMon.Src = am.audioDevice;
                        _introMon.WasPlaying = false;
                        GeneticsPlusPlugin.Log.LogInfo("[MenuMon] intro: watching '" + GoPath(_introMon.Src.transform) + "'");
                    }
                }
                if (_exitMon.Src == null)
                {
                    FieldInfo fi = typeof(MainMenu).GetField("audMan", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    AudioManager am = fi != null ? fi.GetValue(mm) as AudioManager : null;
                    if (am != null && am.audioDevice != null)
                    {
                        _exitMon.Src = am.audioDevice;
                        _exitMon.WasPlaying = false;
                        GeneticsPlusPlugin.Log.LogInfo("[MenuMon] exit: watching '" + GoPath(_exitMon.Src.transform) + "'");
                    }
                }
                MonitorSource(_introMon);
                MonitorSource(_exitMon);
            }
            else
            {
                ResetMon(_introMon);
                ResetMon(_exitMon);
            }

            if (scene == "Game")
            {
                if (_coreMon.Src == null)
                {
                    CoreGameManager cgm = CoreGameManager.Instance;
                    AudioManager coreAm = cgm != null ? cgm.audMan : null;
                    if (coreAm != null && coreAm.audioDevice != null)
                    {
                        _coreMon.Src = coreAm.audioDevice;
                        _coreMon.WasPlaying = false;
                        GeneticsPlusPlugin.Log.LogInfo("[MenuMon] core: watching '" + GoPath(_coreMon.Src.transform) + "'");
                    }
                }
                MonitorSource(_coreMon);

                if (_happyMon.Src == null)
                {
                    HappyBaldi hb = UnityEngine.Object.FindObjectOfType<HappyBaldi>();
                    AudioManager am = hb != null ? HarmonyReflection.GetField<AudioManager>(hb, "audMan") : null;
                    if (am != null && am.audioDevice != null)
                    {
                        _happyMon.Src = am.audioDevice;
                        _happyMon.WasPlaying = false;
                        GeneticsPlusPlugin.Log.LogInfo("[MenuMon] happy: watching '" + GoPath(_happyMon.Src.transform) + "'");
                    }
                }
                MonitorSource(_happyMon);

                foreach (ClassicSwingDoor d in Resources.FindObjectsOfTypeAll<ClassicSwingDoor>())
                {
                    if (d == null || d.door == null || d.door.audMan == null || d.door.audMan.audioDevice == null) continue;
                    if (!d.gameObject.scene.IsValid() || !d.gameObject.activeInHierarchy) continue;
                    AudioSource src = d.door.audMan.audioDevice;
                    bool known = false;
                    for (int i = 0; i < _doorMons.Count; i++) if (_doorMons[i].Src == src) { known = true; break; }
                    if (known) continue;
                    AudioMonState st = new AudioMonState { Src = src, Label = "door:" + GoPath(d.transform) };
                    _doorMons.Add(st);
                    GeneticsPlusPlugin.Log.LogInfo("[MenuMon] " + st.Label + ": watching");
                }
                for (int i = _doorMons.Count - 1; i >= 0; i--)
                {
                    if (_doorMons[i].Src == null) { _doorMons.RemoveAt(i); continue; }
                    MonitorSource(_doorMons[i]);
                }

                if (_cueMon.Src == null && VoiceCuePlayer.Source != null)
                {
                    _cueMon.Src = VoiceCuePlayer.Source;
                    _cueMon.WasPlaying = false;
                    GeneticsPlusPlugin.Log.LogInfo("[MenuMon] cue: watching '" + GoPath(_cueMon.Src.transform) + "'");
                }
                MonitorSource(_cueMon);
            }
            else
            {
                ResetMon(_happyMon);
                ResetMon(_coreMon);
                ResetMon(_cueMon);
                foreach (AudioMonState st in _doorMons) ResetMon(st);
                _doorMons.Clear();
            }
        }

        private static string GoPath(Transform t)
        {
            string s = t.name;
            while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        private static string ClipInfo(AudioClip c)
        {
            if (c == null) return "null";
            return "'" + c.name + "' len=" + c.length.ToString("F2") + "s freq=" + c.frequency + " ch=" + c.channels + " samples=" + c.samples + " load=" + c.loadType;
        }

        private static string SoInfo(SoundObject s)
        {
            if (s == null) return "null";
            return "[" + s.name + "] key='" + s.soundKey + "' type=" + s.soundType + " clip=" + ClipInfo(s.soundClip)
                + " vol=" + s.volumeMultiplier + " sub=" + s.subtitle + " addKeys=" + (s.additionalKeys != null ? s.additionalKeys.Length : 0)
                + " lang=" + ClipInfo(s.testLanguageClip) + " / " + ClipInfo(s.frenchClip) + " / " + ClipInfo(s.japaneseClip);
        }

        private static void DumpAudioManager(StringBuilder sb, AudioManager am, string prefix)
        {
            sb.AppendLine(prefix + "AudioManager on '" + GoPath(am.transform) + "' goActive=" + am.gameObject.activeInHierarchy);
            AudioSource src = am.audioDevice;
            if (src != null)
                sb.AppendLine(prefix + "  audioDevice: clip=" + ClipInfo(src.clip) + " playOnAwake=" + src.playOnAwake + " loop=" + src.loop + " vol=" + src.volume + " isPlaying=" + src.isPlaying + " time=" + src.time.ToString("F2") + " go='" + GoPath(src.transform) + "'");
            else
                sb.AppendLine(prefix + "  audioDevice=null");
            FieldInfo fi = typeof(AudioManager).GetField("soundOnStart", BindingFlags.Instance | BindingFlags.NonPublic);
            SoundObject[] sos = fi != null ? fi.GetValue(am) as SoundObject[] : null;
            sb.AppendLine(prefix + "  soundOnStart=" + (sos != null ? sos.Length : -1));
            if (sos != null)
                for (int i = 0; i < sos.Length; i++)
                    sb.AppendLine(prefix + "    [" + i + "] " + SoInfo(sos[i]));
            SoundObject[] q = am.soundQueue;
            sb.AppendLine(prefix + "  soundQueue=" + (q != null ? q.Length : -1) + " filesQueued=" + am.filesQueued + " IsPlaying=" + am.IsPlaying);
            if (q != null)
                for (int i = 0; i < q.Length && i < am.filesQueued; i++)
                    sb.AppendLine(prefix + "    q[" + i + "] " + SoInfo(q[i]));
            SoundObject[] mem = AudioManager.audioMemory;
            sb.AppendLine(prefix + "  audioMemory(static)=" + (mem != null ? mem.Length : -1) + " memoryPos=" + AudioManager.memoryPos);
            if (mem != null)
                for (int i = 0; i < mem.Length; i++)
                    if (mem[i] != null) sb.AppendLine(prefix + "    mem[" + i + "] " + SoInfo(mem[i]));
        }

        private static void DumpGoDeep(StringBuilder sb, GameObject go, string prefix, int depth)
        {
            sb.AppendLine(prefix + "- '" + go.name + "' activeSelf=" + go.activeSelf + " activeHier=" + go.activeInHierarchy);
            foreach (Component c in go.GetComponents<Component>())
            {
                if (c == null) continue;
                sb.AppendLine(prefix + "    comp " + c.GetType().FullName);
                if (c is AudioManager am) DumpAudioManager(sb, am, prefix + "      ");
                else if (c is AudioSource src) sb.AppendLine(prefix + "      src clip=" + ClipInfo(src.clip) + " playOnAwake=" + src.playOnAwake + " loop=" + src.loop + " vol=" + src.volume + " isPlaying=" + src.isPlaying + " time=" + src.time.ToString("F2"));
                else if (!(c is Transform))
                {
                    foreach (FieldInfo fi in c.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (fi.FieldType.IsPrimitive || fi.FieldType == typeof(string) || fi.FieldType.IsEnum)
                        {
                            object v = fi.GetValue(c);
                            sb.AppendLine(prefix + "      field " + fi.Name + " = " + (v != null ? v.ToString() : "null"));
                        }
                        else if (typeof(UnityEngine.Object).IsAssignableFrom(fi.FieldType))
                        {
                            UnityEngine.Object v = fi.GetValue(c) as UnityEngine.Object;
                            sb.AppendLine(prefix + "      field " + fi.Name + " = " + (v != null ? "'" + v.name + "' (" + v.GetType().Name + ")" : "null"));
                        }
                    }
                }
            }
            if (depth > 0)
                foreach (Transform ch in go.transform)
                    DumpGoDeep(sb, ch.gameObject, prefix + "  ", depth - 1);
        }

        private void MenuDump()
        {
            var sb = new StringBuilder();
            sb.AppendLine("time=" + Time.realtimeSinceStartup.ToString("F1") + " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            foreach (MainMenu mm in Resources.FindObjectsOfTypeAll<MainMenu>())
            {
                if (mm == null) continue;
                GameObject g = mm.gameObject;
                sb.AppendLine("MainMenu on '" + GoPath(g.transform) + "' scene='" + g.scene.name + "' activeHier=" + g.activeInHierarchy + " activeSelf=" + g.activeSelf);
                FieldInfo fi = typeof(MainMenu).GetField("audMan", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                AudioManager am = fi != null ? fi.GetValue(mm) as AudioManager : null;
                if (am != null) DumpAudioManager(sb, am, "  ");
                else sb.AppendLine("  audMan=null");
                sb.AppendLine("  audWow=" + SoInfo(mm.audWow));
                sb.AppendLine("  audBye=" + SoInfo(mm.audBye));
                sb.AppendLine("  introSounds=" + (mm.introSounds != null ? "'" + GoPath(mm.introSounds.transform) + "' activeSelf=" + mm.introSounds.activeSelf + " activeHier=" + mm.introSounds.activeInHierarchy : "null"));
                if (mm.introSounds != null) DumpGoDeep(sb, mm.introSounds, "    ", 3);
            }
            sb.AppendLine("=== All AudioManagers (Resources) ===");
            foreach (AudioManager am in Resources.FindObjectsOfTypeAll<AudioManager>())
            {
                if (am == null) continue;
                sb.AppendLine("* '" + GoPath(am.transform) + "' scene='" + am.gameObject.scene.name + "' activeHier=" + am.gameObject.activeInHierarchy);
                DumpAudioManager(sb, am, "  ");
            }
            sb.AppendLine("=== SoundObjects (Resources) matching Menu/Intro/Greet/Hi/Wow/Bye ===");
            foreach (SoundObject s in Resources.FindObjectsOfTypeAll<SoundObject>())
            {
                if (s == null) continue;
                string n = s.name.ToLowerInvariant();
                string c = s.soundClip != null ? s.soundClip.name.ToLowerInvariant() : "";
                if (n.Contains("menu") || n.Contains("intro") || n.Contains("greet") || n.Contains("ohhi") || n.Contains("wow") || n.Contains("bye") || c.Contains("menu") || c.Contains("intro"))
                    sb.AppendLine("* " + SoInfo(s));
            }
            sb.AppendLine("=== AudioSources (Resources) matching Menu/Intro/Baldi ===");
            foreach (AudioSource src in Resources.FindObjectsOfTypeAll<AudioSource>())
            {
                if (src == null) continue;
                string clip = src.clip != null ? src.clip.name.ToLowerInvariant() : "";
                string go = GoPath(src.transform).ToLowerInvariant();
                if (clip.Contains("menu") || clip.Contains("intro") || go.Contains("intro") || go.Contains("menu") || go.Contains("baldi"))
                    sb.AppendLine("* go='" + GoPath(src.transform) + "' scene='" + src.gameObject.scene.name + "' clip=" + ClipInfo(src.clip) + " playOnAwake=" + src.playOnAwake + " loop=" + src.loop + " isPlaying=" + src.isPlaying + " time=" + src.time.ToString("F2"));
            }
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(_cmdPath), "menudump.txt"), sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] menudump written");
        }

        private static string SafeName(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s ?? "") sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            return sb.ToString();
        }

        private void GoPoster(string tag)
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            if (pm == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] " + tag + ": no player"); return; }

            string[] parts = tag.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            TileController best = null;
            string bestProp = null;
            if (parts.Length >= 3 && parts[1] == "at")
            {
                string[] xz = parts[2].Split(',');
                int tx = int.Parse(xz[0]);
                int tz = int.Parse(xz[1]);
                bestProp = "_Poster" + (xz.Length >= 3 ? xz[2] : "N");
                foreach (TileController tc in Resources.FindObjectsOfTypeAll<TileController>())
                {
                    if (tc == null || tc.mesh == null) continue;
                    if (tc.position.x == tx && tc.position.z == tz) { best = tc; break; }
                }
            }
            else
            {
                foreach (TileController tc in Resources.FindObjectsOfTypeAll<TileController>())
                {
                    if (tc == null || !HarmonyReflection.GetField<bool>(tc, "hasPoster") || tc.mesh == null) continue;
                    MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                    tc.mesh.GetPropertyBlock(mpb);
                    foreach (string prop in new[] { "_PosterN", "_PosterE", "_PosterS", "_PosterW" })
                    {
                        Texture t = mpb.GetTexture(prop);
                        if (t == null || t.name == "Transparent") continue;
                        if (best == null) { best = tc; bestProp = prop; }
                    }
                }
            }
            if (best == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] " + tag + ": no poster tile found"); return; }

            Vector3 center = best.transform.position;
            Vector3 normal;
            switch (bestProp)
            {
                case "_PosterN": normal = Vector3.forward; break;
                case "_PosterE": normal = Vector3.right; break;
                case "_PosterS": normal = Vector3.back; break;
                default: normal = Vector3.left; break;
            }
            bool flip = tag.Contains("flip");
            Vector3 side = flip ? -normal : normal;
            Vector3 pos = center + side * 3.4f;
            pos.y = pm.transform.position.y;
            Vector3 lookDir = -side;
            pm.transform.position = pos;
            pm.transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] " + tag + ": tilePos=" + best.position.x + "," + best.position.z + " prop=" + bestProp + " normal=" + normal + " -> player pos=" + pos.ToString("F2") + " rot=" + pm.transform.eulerAngles.ToString("F0"));
        }
        private Notebook _nb;

        private void NbDump()
        {
            string dir = Path.GetDirectoryName(_cmdPath);
            var sb = new StringBuilder();
            foreach (Notebook nb in Resources.FindObjectsOfTypeAll<Notebook>())
            {
                if (nb == null) continue;
                sb.AppendLine("Notebook " + PathOf(nb.transform) + " active=" + nb.gameObject.activeInHierarchy + " pos=" + nb.transform.position.ToString("F2") + " lossyScale=" + nb.transform.lossyScale.ToString("F2") + " rot=" + nb.transform.eulerAngles.ToString("F0"));
                SpriteRenderer nbSr = HarmonyReflection.GetField<SpriteRenderer>(nb, "sprite");
                if (nbSr != null)
                {
                    sb.AppendLine("   sr sprite=" + DumpSprite(nbSr.sprite) + " bounds=" + nbSr.bounds.size.ToString("F3") + " srObj=" + PathOf(nbSr.transform) + " srLocalPos=" + nbSr.transform.localPosition.ToString("F2") + " srScale=" + nbSr.transform.lossyScale.ToString("F2") + " srRot=" + nbSr.transform.eulerAngles.ToString("F0") + " enabled=" + nbSr.enabled + " color=" + nbSr.color);
                    if (nbSr.sprite != null) SaveSpritePng(nbSr.sprite, Path.Combine(dir, "nb_sr_" + SafeName(nbSr.sprite.name) + ".png"));
                }
                Sprite[] arr = HarmonyReflection.GetField<Sprite[]>(nb, "sprites");
                if (arr != null)
                {
                    sb.AppendLine("   sprites count=" + arr.Length);
                    foreach (Sprite s in arr)
                    {
                        sb.AppendLine("      " + DumpSprite(s) + " bounds=" + (s != null ? s.bounds.size.ToString("F3") : "null"));
                        if (s != null) SaveSpritePng(s, Path.Combine(dir, "nb_arr_" + SafeName(s.name) + ".png"));
                    }
                }
                if (nb.icon != null && nb.icon.sprite != null)
                    sb.AppendLine("   icon sprite=" + DumpSprite(nb.icon.sprite.sprite) + " enabled=" + nb.icon.sprite.enabled);
                else sb.AppendLine("   icon=" + (nb.icon == null ? "null" : "no sprite"));
            }
            CoreGameManager cgm = CoreGameManager.Instance;
            if (cgm != null)
            {
                HudManager[] huds = HarmonyReflection.GetField<HudManager[]>(cgm, "huds");
                if (huds != null)
                {
                    for (int h = 0; h < huds.Length; h++)
                    {
                        HudManager hud = huds[h];
                        if (hud == null) continue;
                        TMP_Text[] tb = HarmonyReflection.GetField<TMP_Text[]>(hud, "textBox");
                        sb.AppendLine("HUD[" + h + "] " + PathOf(hud.transform) + " textBox=" + (tb == null ? "null" : tb.Length.ToString()));
                        if (tb != null)
                            for (int i = 0; i < tb.Length; i++)
                                sb.AppendLine("   textBox[" + i + "] name='" + (tb[i] != null ? tb[i].name : "null") + "' text='" + (tb[i] != null ? tb[i].text : "") + "'");
                    }
                }
            }
            File.WriteAllText(Path.Combine(dir, "nbdump.txt"), sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] nbdump written");
        }

        private Notebook FindActiveNotebook()
        {
            Notebook best = null;
            foreach (Notebook nb in Resources.FindObjectsOfTypeAll<Notebook>())
            {
                if (nb == null || !nb.gameObject.activeInHierarchy) continue;
                SpriteRenderer nbSr = HarmonyReflection.GetField<SpriteRenderer>(nb, "sprite");
                if (nbSr == null || !nbSr.enabled || !nbSr.gameObject.activeInHierarchy) continue;
                if (best == null || string.CompareOrdinal(nb.name, best.name) < 0) best = nb;
            }
            return best;
        }

        private bool IsNotebookVisible(Notebook nb)
        {
            if (nb == null || !nb.gameObject.activeInHierarchy) return false;
            SpriteRenderer nbSr = HarmonyReflection.GetField<SpriteRenderer>(nb, "sprite");
            return nbSr != null && nbSr.gameObject.activeInHierarchy;
        }

        private void NbView(string tag)
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            if (pm == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] " + tag + ": no player"); return; }
            Notebook nb = FindActiveNotebook();
            if (nb == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] " + tag + ": no notebook"); return; }
            _nb = nb;
            Vector3 t = HarmonyReflection.GetField<SpriteRenderer>(nb, "sprite").bounds.center;
            // optional direction letter: N(+z) S(-z) E(+x) W(-x)
            Vector3 dir = Vector3.back;
            if (tag.EndsWith("N")) dir = Vector3.forward;
            else if (tag.EndsWith("S")) dir = Vector3.back;
            else if (tag.EndsWith("E")) dir = Vector3.right;
            else if (tag.EndsWith("W")) dir = Vector3.left;
            Vector3 pos = new Vector3(t.x, pm.transform.position.y, t.z) + dir * 4.2f;
            pm.transform.position = pos;
            Vector3 look = t - pos; look.y = 0f;
            if (look.sqrMagnitude < 0.001f) look = -dir;
            pm.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] " + tag + ": notebook=" + nb.name + " target=" + t.ToString("F2") + " playerPos=" + pos.ToString("F2") + " rot=" + pm.transform.eulerAngles.ToString("F0"));
        }

        private void KeysDump()
        {
            try
            {
                InputManager im = InputManager.Instance;
                if (im == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] keysdump: no InputManager"); return; }
                Rewired.Player player = HarmonyReflection.GetField<Rewired.Player>(im, "reInput");
                if (player == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] keysdump: no reInput"); return; }
                foreach (string action in new[] { "LookBack", "Interact", "Run", "UseItem" })
                {
                    foreach (Rewired.ActionElementMap aem in player.controllers.maps.ButtonMapsWithAction(action, true))
                        GeneticsPlusPlugin.Log.LogInfo("[DebugView] keysdump: action=" + action + " controller=" + aem.controllerMap.controllerType + " element='" + aem.elementIdentifierName + "' id=" + aem.elementIdentifierId);
                }
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] keysdump: name(LookBack)='" + im.GetInputButtonName("LookBack") + "' name(Interact)='" + im.GetInputButtonName("Interact") + "'");
            }
            catch (System.Exception ex)
            {
                GeneticsPlusPlugin.Log.LogWarning("[DebugView] keysdump failed: " + ex.Message);
            }
        }

        private void LookBackState()
        {
            GameCamera gc = CoreGameManager.Instance != null ? CoreGameManager.Instance.GetCamera(0) : null;
            InputManager im = InputManager.Instance;
            bool held = im != null && im.GetDigitalInput("LookBack", false);
            Camera view = gc != null ? HarmonyReflection.GetField<Camera>(gc, "camCom") : null;
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] lbstate: LookBack=" + held
                + " rigRot=" + (gc != null ? gc.transform.eulerAngles.ToString("F1") : "null")
                + " camFwd=" + (view != null ? view.transform.forward.ToString("F2") : "null"));
        }

        private static void SetFieldValue(object instance, string fieldName, object value)
        {
            FieldInfo fi = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (fi != null) fi.SetValue(instance, value);
            else GeneticsPlusPlugin.Log.LogWarning("[DebugView] field not found: " + instance.GetType().Name + "." + fieldName);
        }

        private void JumpRopeStart()
        {
            Playtime pt = UnityEngine.Object.FindObjectOfType<Playtime>();
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            if (pt == null || pm == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] jrstart: no Playtime/player"); return; }
            Jumprope pre = HarmonyReflection.GetField<Jumprope>(pt, "jumpropePre");
            if (pre == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] jrstart: no jumpropePre"); return; }
            Jumprope jp = UnityEngine.Object.Instantiate(pre);
            jp.name = "DebugJumprope(Clone)";
            SetFieldValue(jp, "player", pm);
            SetFieldValue(jp, "playtime", pt);
            SetFieldValue(pt, "currentJumprope", jp);
            SetFieldValue(pt, "playing", true);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] jrstart: jumprope instantiated for player '" + pm.name + "'");
        }

        private void JumpRopeState()
        {
            Jumprope jp = UnityEngine.Object.FindObjectOfType<Jumprope>();
            if (jp == null) { GeneticsPlusPlugin.Log.LogInfo("[DebugView] jrstate: no Jumprope"); return; }
            TMP_Text instr = HarmonyReflection.GetField<TMP_Text>(jp, "instructionsTmp");
            TMP_Text count = HarmonyReflection.GetField<TMP_Text>(jp, "countTmp");
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] jrstate: jumps=" + HarmonyReflection.GetField<int>(jp, "jumps")
                + " height=" + HarmonyReflection.GetField<float>(jp, "height").ToString("F2")
                + " maxHeight=" + HarmonyReflection.GetField<float>(jp, "maxHeight").ToString("F2")
                + " maxJumps=" + HarmonyReflection.GetField<int>(jp, "maxJumps")
                + " totalPoints=" + HarmonyReflection.GetField<int>(jp, "totalPoints")
                + " ropeDelay=" + HarmonyReflection.GetField<float>(jp, "ropeDelay").ToString("F2")
                + " ropeTime=" + HarmonyReflection.GetField<float>(jp, "ropeTime").ToString("F2")
                + " jumpBuffer=" + HarmonyReflection.GetField<float>(jp, "jumpBuffer").ToString("F2")
                + " instr='" + (instr != null ? instr.text.Replace("\n", "\\n") : "null") + "'"
                + " count='" + (count != null ? count.text : "null") + "'");
        }

        private void NbClick()
        {
            Notebook nb = IsNotebookVisible(_nb) ? _nb : FindActiveNotebook();
            if (nb == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] nbclick: no notebook"); return; }
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] nbclick: clicking '" + nb.name + "'");
            nb.Clicked(0);
            NbState();
        }

        private void NbState()
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            BaseGameManager bgm = BaseGameManager.Instance;
            string found = "?";
            if (bgm != null)
            {
                FieldInfo fi = typeof(BaseGameManager).GetField("foundNotebooks", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (fi != null) found = fi.GetValue(bgm).ToString();
            }
            string yctp = "n/a";
            string spoop = "n/a";
            string quarter = "n/a";
            ClassicBaseManager cbm = bgm as ClassicBaseManager;
            if (cbm != null)
            {
                FieldInfo yf = typeof(ClassicBaseManager).GetField("currentYctp", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                yctp = yf != null ? (yf.GetValue(cbm) != null ? "OPEN" : "null") : "nofield";
                spoop = cbm.spoopMode.ToString();
                FieldInfo qf = typeof(ClassicGameManager).GetField("quarter", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (qf != null)
                {
                    Pickup q = qf.GetValue(cbm) as Pickup;
                    quarter = q == null ? "null" : (q.gameObject.activeInHierarchy ? "ACTIVE" : "inactive");
                }
            }
            int npcs = bgm != null && bgm.Ec != null && bgm.Ec.Npcs != null ? bgm.Ec.Npcs.Count : -1;
            HappyBaldi hbObj = UnityEngine.Object.FindObjectOfType<HappyBaldi>();
            string happy = "none";
            if (hbObj != null)
            {
                FieldInfo af = typeof(HappyBaldi).GetField("activated", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                string act = af != null ? af.GetValue(hbObj).ToString() : "?";
                happy = "present(act=" + act + ")";
            }
            string midi = "?";
            MusicManager mm = MusicManager.Instance;
            if (mm != null)
            {
                try
                {
                    FieldInfo mpf = typeof(MusicManager).GetField("midiPlayer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    object mp = mpf != null ? mpf.GetValue(mm) : null;
                    string mname = "?";
                    if (mp != null)
                    {
                        PropertyInfo pi = mp.GetType().GetProperty("MPTK_MidiName", BindingFlags.Instance | BindingFlags.Public);
                        if (pi != null) mname = pi.GetValue(mp, null) as string ?? "null";
                    }
                    FieldInfo plf = typeof(MusicManager).GetField("midiPlaying", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    bool playing = plf != null && plf.GetValue(mm) is bool && (bool)plf.GetValue(mm);
                    midi = mname + (playing ? "(playing)" : "(stopped)");
                }
                catch { midi = "err"; }
            }
            string text0 = "?";
            if (cgm != null)
            {
                HudManager hud = cgm.GetHud(0);
                if (hud != null)
                {
                    TMP_Text[] tb = HarmonyReflection.GetField<TMP_Text[]>(hud, "textBox");
                    if (tb != null && tb.Length > 0 && tb[0] != null) text0 = tb[0].text;
                }
            }
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] nbstate: timeScale=" + Time.timeScale.ToString("F2") + " foundNotebooks=" + found + " spoop=" + spoop + " quarter=" + quarter + " npcs=" + npcs + " happyBaldi=" + happy + " midi='" + midi + "' currentYctp=" + yctp + " hudText0='" + text0 + "'");
        }

        private static string CurveKeys(AnimationCurve c)
        {
            if (c == null) return "null";
            var sb = new StringBuilder();
            foreach (Keyframe k in c.keys)
                sb.Append("(" + k.time.ToString("F2") + "," + k.value.ToString("F2") + ")");
            return sb.ToString();
        }

        private void SpeedDump()
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            BaseGameManager bgm = BaseGameManager.Instance;
            int found = bgm != null ? bgm.FoundNotebooks : -1;
            var sb = new StringBuilder();
            sb.Append("[DebugView] spd: found=" + found);
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            PlayerMovement plm = pm != null ? HarmonyReflection.GetField<PlayerMovement>(pm, "plm") : null;
            if (plm != null)
                sb.Append(" | player walk=" + plm.walkSpeed.ToString("F2") + " run=" + plm.runSpeed.ToString("F2") +
                          " stamina=" + plm.stamina.ToString("F2") + "/" + plm.staminaMax.ToString("F2") +
                          " drop=" + plm.staminaDrop.ToString("F2") + " rise=" + plm.staminaRise.ToString("F2"));
            Baldi baldi = UnityEngine.Object.FindObjectOfType<Baldi>();
            if (baldi == null) sb.Append(" | no baldi");
            else
            {
                FieldInfo speedF = typeof(Baldi).GetField("speed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo angerF = typeof(Baldi).GetField("anger", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo extraF = typeof(Baldi).GetField("extraAnger", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo delayF = typeof(Baldi).GetField("delay", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo mpF = typeof(Baldi).GetField("movementPortion", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo scF = typeof(Baldi).GetField("speedCurve", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo slF = typeof(Baldi).GetField("slapCurve", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                sb.Append(" | baldi speed=" + (speedF != null ? speedF.GetValue(baldi).ToString() : "?") +
                          " anger=" + (angerF != null ? angerF.GetValue(baldi).ToString() : "?") +
                          " extra=" + (extraF != null ? extraF.GetValue(baldi).ToString() : "?") +
                          " baseSpeed=" + baldi.baseSpeed.ToString("F2") +
                          " baseAnger=" + baldi.baseAnger.ToString("F2") +
                          " speedMult=" + baldi.speedMultiplier.ToString("F2") +
                          " slapSpeedScale=" + baldi.slapSpeedScale.ToString("F2") +
                          " extraDrain=" + baldi.extraAngerDrain.ToString("F2") +
                          " delay=" + (delayF != null ? delayF.GetValue(baldi).ToString() : "?") +
                          " movementPortion=" + (mpF != null ? mpF.GetValue(baldi).ToString() : "?"));
                AnimationCurve sc = scF != null ? scF.GetValue(baldi) as AnimationCurve : null;
                AnimationCurve sl = slF != null ? slF.GetValue(baldi) as AnimationCurve : null;
                sb.Append(" | speedCurve=" + CurveKeys(sc) + " | slapCurve=" + CurveKeys(sl));
                Navigator nav = HarmonyReflection.GetField<Navigator>(baldi, "navigator");
                if (nav != null) sb.Append(" | nav speed=" + nav.speed.ToString("F2") + " maxSpeed=" + nav.maxSpeed.ToString("F2") + " accel=" + nav.accel.ToString("F2"));
            }
            GeneticsPlusPlugin.Log.LogInfo(sb.ToString());
        }

        private void BeginSpdTrack()
        {
            Baldi b = UnityEngine.Object.FindObjectOfType<Baldi>();
            if (b == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] spdtrack: no baldi"); return; }
            _spdTrackLastPos = b.transform.position;
            _spdDist = 0f;
            _spdStart = Time.unscaledTime;
            _spdNextLog = _spdStart;
            _spdTrackUntil = _spdStart + 10f;
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] spdtrack: start pos=" + b.transform.position.ToString("F1"));
        }

        private void TrackSpeed()
        {
            Baldi b = UnityEngine.Object.FindObjectOfType<Baldi>();
            if (b == null) { _spdTrackUntil = 0f; return; }
            Vector3 p = b.transform.position;
            _spdDist += Vector3.Distance(p, _spdTrackLastPos);
            _spdTrackLastPos = p;
            if (Time.unscaledTime >= _spdNextLog)
            {
                _spdNextLog += 0.25f;
                Navigator nav = HarmonyReflection.GetField<Navigator>(b, "navigator");
                FieldInfo speedF = typeof(Baldi).GetField("speed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo slapDistF = typeof(Baldi).GetField("slapDistance", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo slapTotalF = typeof(Baldi).GetField("slapTotal", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] spdtrk t=" + (Time.unscaledTime - _spdStart).ToString("F2") + " pos=" + p.ToString("F1") +
                    " navSpeed=" + (nav != null ? nav.speed.ToString("F2") : "?") + " navMax=" + (nav != null ? nav.maxSpeed.ToString("F2") : "?") +
                    " baldiSpeed=" + (speedF != null ? speedF.GetValue(b).ToString() : "?") +
                    " slapDist=" + (slapDistF != null ? slapDistF.GetValue(b).ToString() : "?") +
                    " slapTotal=" + (slapTotalF != null ? slapTotalF.GetValue(b).ToString() : "?") +
                    " dist=" + _spdDist.ToString("F2"));
            }
            if (Time.unscaledTime >= _spdTrackUntil)
            {
                float dur = Time.unscaledTime - _spdStart;
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] spdtrack done: dist=" + _spdDist.ToString("F2") + " over " + dur.ToString("F2") + "s => avg=" + (_spdDist / dur).ToString("F2") + " u/s");
                _spdTrackUntil = 0f;
            }
        }

        private void ShaderDump()
        {
            var sb = new StringBuilder();
            var groups = new Dictionary<string, List<Renderer>>();
            foreach (Renderer r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                Material m = r.sharedMaterial;
                string sn = (m != null && m.shader != null) ? m.shader.name : "null";
                string key = r.GetType().Name + " / " + sn;
                List<Renderer> list;
                if (!groups.TryGetValue(key, out list)) { list = new List<Renderer>(); groups[key] = list; }
                list.Add(r);
            }
            foreach (KeyValuePair<string, List<Renderer>> kv in groups)
            {
                sb.AppendLine("GROUP " + kv.Key + " count=" + kv.Value.Count);
                Renderer r = kv.Value[0];
                Material m = r.sharedMaterial;
                sb.AppendLine("  sample=" + r.gameObject.name + " mat=" + (m != null ? m.name : "null") +
                    " srColor=" + (r is SpriteRenderer ? ((SpriteRenderer)r).color.ToString("F2") : "-"));
                if (m == null || m.shader == null) continue;
                Shader sh = m.shader;
                int n = sh.GetPropertyCount();
                for (int i = 0; i < n; i++)
                {
                    string pn = sh.GetPropertyName(i);
                    string val = "";
                    try { Color c = m.GetColor(pn); val += " c=" + c.ToString("F2"); } catch { }
                    try { float f = m.GetFloat(pn); val += " f=" + f.ToString("F2"); } catch { }
                    try { Texture t = m.GetTexture(pn); if (t != null) val += " t=" + t.name; } catch { }
                    sb.AppendLine("    prop " + pn + val);
                }
            }
            string outPath = Path.Combine(Path.GetDirectoryName(_cmdPath), "shaddump.txt");
            File.WriteAllText(outPath, sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] shaddump written: " + groups.Count + " groups");
        }

        private void DarkCfg(string cmd)
        {
            string[] parts = cmd.Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            float v;
            if (parts.Length >= 3 && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v))
            {
                string k = parts[1].ToLowerInvariant();
                if (k == "dark" && GeneticsPlusPlugin.DarkBrightness != null) GeneticsPlusPlugin.DarkBrightness.Value = v;
                else if (k == "beam" && GeneticsPlusPlugin.FlashlightBrightness != null) GeneticsPlusPlugin.FlashlightBrightness.Value = v;
                else if (k == "range" && GeneticsPlusPlugin.FlashlightRange != null) GeneticsPlusPlugin.FlashlightRange.Value = v;
                else if (k == "angle" && GeneticsPlusPlugin.FlashlightHalfAngle != null) GeneticsPlusPlugin.FlashlightHalfAngle.Value = v;
            }
            if (GeneticsPlusPlugin.DarkBrightness != null)
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] darkcfg: dark=" + GeneticsPlusPlugin.DarkBrightness.Value.ToString("F2") + " beam=" + GeneticsPlusPlugin.FlashlightBrightness.Value.ToString("F2") +
                    " range=" + GeneticsPlusPlugin.FlashlightRange.Value.ToString("F1") + " angle=" + GeneticsPlusPlugin.FlashlightHalfAngle.Value.ToString("F0"));
        }

        private void LightDiag()
        {
            var sb = new StringBuilder("[DebugView] lightd:");
            BaseGameManager bgm = BaseGameManager.Instance;
            EnvironmentController ec = bgm != null ? bgm.Ec : null;
            CoreGameManager cgm = CoreGameManager.Instance;
            if (cgm != null) sb.Append(" lightsOut=" + cgm.lightsOut + " lightMapPaused=" + CoreGameManager.lightMapPaused);
            if (ec != null)
            {
                sb.Append(" standardDark=" + ec.standardDarkLevel.ToString("F3"));
                sb.Append(" lightMode=" + ec.lightMode);
                sb.Append(" lightingOverride=" + ec.lightingOverride);
                FieldInfo flf = typeof(EnvironmentController).GetField("flickerLights", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (flf != null) sb.Append(" flicker=" + flf.GetValue(ec) + "/" + (ec.lightsToFlicker != null ? ec.lightsToFlicker.Count : -1));
                FieldInfo lf = typeof(EnvironmentController).GetField("lighting", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (lf != null) { object v = lf.GetValue(ec); sb.Append(" lighting=" + (v is Color ? ((Color)v).ToString("F3") : "?")); }
                sb.Append(" lights=" + (ec.lights != null ? ec.lights.Count : -1));
            }
            if (cgm != null && cgm.lightMapTexture != null)
            {
                try
                {
                    sb.Append(" lightTex=" + cgm.lightMapTexture.width + "x" + cgm.lightMapTexture.height + " filter=" + cgm.lightMapTexture.filterMode);
                    Color32[] px = cgm.lightMapTexture.GetPixels32();
                    double r = 0, g = 0, b = 0; long n = 0;
                    int step = System.Math.Max(1, px.Length / 4000);
                    for (int i = 0; i < px.Length; i += step) { r += px[i].r; g += px[i].g; b += px[i].b; n++; }
                    sb.Append(" lightmapAvg=(" + (r / n).ToString("F0") + "," + (g / n).ToString("F0") + "," + (b / n).ToString("F0") + ")");
                }
                catch (System.Exception ex) { sb.Append(" lightmapErr=" + ex.Message); }
            }
            sb.Append(" skybox=" + Shader.GetGlobalColor("_SkyboxColor").ToString("F3"));
            sb.Append(" fog=" + Shader.GetGlobalColor("_FogColor").ToString("F3") + "/" + Shader.GetGlobalFloat("_FogStrength").ToString("F2"));
            if (bgm != null)
            {
                BindingFlags bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                foreach (string fn in new string[] { "allNotebooksFound", "elevatorsToClose", "elevatorsClosed", "forceCloseAllElevators", "freezeAllElevators" })
                {
                    FieldInfo fi = typeof(BaseGameManager).GetField(fn, bf);
                    if (fi != null) sb.Append(" " + fn + "=" + fi.GetValue(bgm));
                }
            }
            if (ec != null && ec.elevators != null)
            {
                sb.Append(" elevators=" + ec.elevators.Count);
                for (int i = 0; i < ec.elevators.Count; i++)
                {
                    Elevator el = ec.elevators[i];
                    if (el == null) continue;
                    sb.Append(" | elv" + i + " pos=" + el.transform.position.ToString("F0") + " open=" + el.IsOpen + " spawn=" + el.IsSpawn + " hasPlayer=" + el.ColliderGroup.HasPlayer + " insidePlayer=" + el.InsideCollider.HasPlayer);
                }
            }
            foreach (Camera cam in Resources.FindObjectsOfTypeAll<Camera>())
            {
                if (cam == null || !cam.gameObject.activeInHierarchy) continue;
                sb.Append(" | cam " + cam.name + " bg=" + cam.backgroundColor.ToString("F3") + " clear=" + cam.clearFlags);
            }
            GeneticsPlusPlugin.Log.LogInfo(sb.ToString());
        }

        private void Die()
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            if (cgm == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] die: no cgm"); return; }
            PlayerManager pm = cgm.GetPlayer(0);
            Baldi baldi = UnityEngine.Object.FindObjectOfType<Baldi>();
            if (pm == null || baldi == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] die: pm=" + (pm != null) + " baldi=" + (baldi != null)); return; }
            FieldInfo livesFi = typeof(CoreGameManager).GetField("lives", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            FieldInfo extraFi = typeof(CoreGameManager).GetField("extraLives", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] die: lives=" + (livesFi != null ? livesFi.GetValue(cgm) : "?") + " extraLives=" + (extraFi != null ? extraFi.GetValue(cgm) : "?"));
            if (livesFi != null) livesFi.SetValue(cgm, 0);
            if (extraFi != null) extraFi.SetValue(cgm, 0);
            cgm.EndGame(pm.transform, baldi, false);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] die: EndGame invoked");
        }

        private void SaveStaminometer()
        {
            string dir = Path.GetDirectoryName(_cmdPath);
            var sb = new StringBuilder();
            var seenTex = new HashSet<string>();
            foreach (Sprite s in Resources.FindObjectsOfTypeAll<Sprite>())
            {
                if (s == null || !s.name.StartsWith("Staminometer")) continue;
                sb.AppendLine(DumpSprite(s));
                if (s.texture != null && seenTex.Add(s.texture.name))
                    SaveSpritePng(s, Path.Combine(dir, "stam_sheet_" + s.texture.name + ".png"));
            }
            File.WriteAllText(Path.Combine(dir, "stam_info.txt"), sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] savestam written");
        }

        private void SaveBsodaTextures()
        {
            string dir = Path.GetDirectoryName(_cmdPath);
            foreach (ItemObject io in Resources.FindObjectsOfTypeAll<ItemObject>())
            {
                if (io == null || io.itemType != Items.Bsoda) continue;
                SaveSpritePng(io.itemSpriteSmall, Path.Combine(dir, "tex_BsodaIcon_Small.png"));
                SaveSpritePng(io.itemSpriteLarge, Path.Combine(dir, "tex_BsodaIcon_Large.png"));
                if (io.item != null)
                    foreach (SpriteRenderer sr in io.item.GetComponentsInChildren<SpriteRenderer>(true))
                        if (sr.sprite != null) SaveSpritePng(sr.sprite, Path.Combine(dir, "tex_" + sr.sprite.name + ".png"));
            }
        }

        private void DropPickup()
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            Pickup[] pickups = UnityEngine.Object.FindObjectsOfType<Pickup>();
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] droppickup: pickups in scene = " + pickups.Length);
            if (pm == null || pickups.Length == 0) return;
            ItemObject bsoda = null;
            foreach (ItemObject io in Resources.FindObjectsOfTypeAll<ItemObject>())
                if (io != null && io.itemType == Items.Bsoda) { bsoda = io; break; }
            if (bsoda == null) return;
            Pickup pk = pickups[0];
            pk.AssignItem(bsoda);
            Vector3 f = pm.transform.forward; f.y = 0; if (f.sqrMagnitude < 0.001f) f = Vector3.forward; f.Normalize();
            pk.transform.position = pm.transform.position + f * 6f;
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] droppickup: pickup sprite=" + (pk.itemSprite != null && pk.itemSprite.sprite != null ? pk.itemSprite.sprite.name : "null") + " bounds=" + (pk.itemSprite != null && pk.itemSprite.sprite != null ? pk.itemSprite.sprite.bounds.size.ToString() : "-"));
        }

        private void GiveZesty()
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            if (pm == null || pm.itm == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] givezesty: no player"); return; }
            ItemObject item = null;
            foreach (ItemObject io in Resources.FindObjectsOfTypeAll<ItemObject>())
                if (io != null && io.itemType == Items.ZestyBar) { item = io; break; }
            if (item == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] givezesty: no ZestyBar ItemObject found"); return; }
            pm.itm.AddItem(item);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] givezesty: added " + item.name + " (nameKey=" + item.nameKey + ")");
        }

        private void GiveBoots()
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            if (pm == null || pm.itm == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] giveboots: no player"); return; }
            ItemObject boots = null;
            foreach (ItemObject io in Resources.FindObjectsOfTypeAll<ItemObject>())
                if (io != null && io.itemType == Items.Boots) { boots = io; break; }
            if (boots == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] giveboots: no Boots ItemObject found"); return; }
            pm.itm.AddItem(boots);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] giveboots: added " + boots.name + " (nameKey=" + boots.nameKey + ")");
            for (int i = 0; i < pm.itm.items.Length; i++)
            {
                if (pm.itm.items[i] == boots)
                {
                    pm.itm.selectedItem = i;
                    GeneticsPlusPlugin.Log.LogInfo("[DebugView] giveboots: boots in slot " + i);
                    break;
                }
            }
            MethodInfo updateSelect = typeof(ItemManager).GetMethod("UpdateSelect", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (updateSelect != null) updateSelect.Invoke(pm.itm, null);
            HudManager hud = cgm.GetHud(0);
            Sprite resolved = ItemLookup.ResolveItemSprite(boots);
            TMP_Text title = HarmonyReflection.GetField<TMP_Text>(hud, "itemTitle");
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] giveboots: resolvedIcon=" + (resolved != null ? resolved.name + " " + resolved.texture.width + "x" + resolved.texture.height : "default") +
                " title='" + (title != null ? title.text : "null") + "'");
        }

        private void BootsDump()
        {
            string dir = Path.GetDirectoryName(_cmdPath);
            var sb = new StringBuilder();
            ITM_Boots[] all = Resources.FindObjectsOfTypeAll<ITM_Boots>();
            sb.AppendLine("ITM_Boots found: " + all.Length);
            foreach (ITM_Boots b in all)
            {
                if (b == null) continue;
                sb.AppendLine("ITM_Boots on '" + b.gameObject.name + "' active=" + b.gameObject.activeInHierarchy);
                foreach (Transform t in b.GetComponentsInChildren<Transform>(true))
                {
                    var comps = new StringBuilder();
                    UnityEngine.UI.Image img = t.GetComponent<UnityEngine.UI.Image>();
                    if (img != null) comps.Append(" Image[sprite=" + (img.sprite != null ? img.sprite.name + " tex=" + (img.sprite.texture != null ? img.sprite.texture.name + " " + img.sprite.texture.width + "x" + img.sprite.texture.height : "null") : "null") + " rect=" + img.rectTransform.rect.size + " pos=" + img.rectTransform.anchoredPosition + " enabled=" + img.enabled + " color=" + img.color + "]");
                    SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
                    if (sr != null) comps.Append(" SR[sprite=" + (sr.sprite != null ? sr.sprite.name : "null") + "]");
                    foreach (Component comp in t.GetComponents<Component>())
                    {
                        if (comp == null) continue;
                        System.Type ct = comp.GetType();
                        if (ct.Name != "Animator") continue;
                        PropertyInfo ctlProp = ct.GetProperty("runtimeAnimatorController", BindingFlags.Instance | BindingFlags.Public);
                        object ctl = ctlProp != null ? ctlProp.GetValue(comp, null) : null;
                        object enabled = ct.GetProperty("enabled", BindingFlags.Instance | BindingFlags.Public).GetValue(comp, null);
                        comps.Append(" Animator[ctl=" + (ctl != null ? ((UnityEngine.Object)ctl).name : "null") + " enabled=" + enabled + "]");
                        if (ctl != null)
                        {
                            PropertyInfo clipsProp = ctl.GetType().GetProperty("animationClips", BindingFlags.Instance | BindingFlags.Public);
                            System.Array clips = clipsProp != null ? clipsProp.GetValue(ctl, null) as System.Array : null;
                            if (clips != null)
                            {
                                foreach (object clip in clips)
                                {
                                    if (clip == null) continue;
                                    PropertyInfo np = clip.GetType().GetProperty("name");
                                    PropertyInfo lp = clip.GetType().GetProperty("length");
                                    comps.Append(" clip=" + np.GetValue(clip, null) + "(" + ((float)lp.GetValue(clip, null)).ToString("F2") + "s)");
                                }
                            }
                        }
                    }
                    sb.AppendLine("  " + PathOf(t) + comps);
                }
            }
            foreach (Sprite s in Resources.FindObjectsOfTypeAll<Sprite>())
            {
                if (s == null) continue;
                if (s.name.IndexOf("boot", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                sb.AppendLine("SPRITE " + DumpSprite(s));
                if (s.texture != null) SaveSpritePng(s, Path.Combine(dir, "boots_spr_" + SafeName(s.name) + ".png"));
            }
            File.WriteAllText(Path.Combine(dir, "bootsdump.txt"), sb.ToString());
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] bootsdump written");
        }

        private void GiveBsoda()
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            if (pm == null || pm.itm == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] givebsoda: no player"); return; }
            ItemObject bsoda = null;
            foreach (ItemObject io in Resources.FindObjectsOfTypeAll<ItemObject>())
                if (io != null && io.itemType == Items.Bsoda) { bsoda = io; break; }
            if (bsoda == null) { GeneticsPlusPlugin.Log.LogWarning("[DebugView] givebsoda: no Bsoda ItemObject found"); return; }
            pm.itm.AddItem(bsoda);
            GeneticsPlusPlugin.Log.LogInfo("[DebugView] givebsoda: added " + bsoda.name + " (nameKey=" + bsoda.nameKey + ")");
        }

        private void LateUpdate()
        {
            PollCommands();
            MonitorIntroAudio();
            if (_spdTrackUntil > 0f) TrackSpeed();
            TraceCanvasState();

            CoreGameManager cgm = CoreGameManager.Instance;
            if (cgm == null) return;

            BaseGameManager bgm = BaseGameManager.Instance;
            _diagTimer += Time.unscaledDeltaTime;
            if (_diagTimer > 1f)
            {
                _diagTimer = 0f;
                string info = "[DbgDiag] cgm=" + (cgm != null) + " bgm=" + (bgm != null ? bgm.GetType().Name : "null");
                if (bgm != null && bgm.Ec != null)
                {
                    var npcs = bgm.Ec.Npcs;
                    info += " npcs=" + (npcs != null ? npcs.Count.ToString() : "null");
                    if (npcs != null)
                    {
                        for (int i = 0; i < npcs.Count && i < 6; i++)
                            info += " [" + i + "]=" + (npcs[i] != null ? npcs[i].Character.ToString() : "null");
                    }
                    Baldi gb = bgm.Ec.GetBaldi();
                    info += " GetBaldi=" + (gb != null ? gb.name : "null");
                }
                GeneticsPlusPlugin.Log.LogInfo(info);
            }

            if (bgm == null || bgm.Ec == null) return;
            Baldi baldi = bgm.Ec.GetBaldi();
            if (baldi == null) return;

            if (_cmd == "normal" || _cmd == "chase" || _cmd == "vanilla" || _cmd.StartsWith("ctest"))
            {
                PlayerManager pm = cgm.GetPlayer(0);
                if (pm == null) return;
                Transform pt = pm.transform;
                Vector3 f = pt.forward;
                f.y = 0f;
                if (f.sqrMagnitude < 0.001f) f = Vector3.forward;
                f.Normalize();
                Vector3 pos = pt.position + f * 7.0f;
                if (_cmd == "chase") pos.x += Mathf.Sin(Time.unscaledTime * 8f) * 0.7f;
                pos.y = baldi.transform.position.y;
                baldi.transform.position = pos;

                if (_cmd.StartsWith("ctest") && baldi.spriteRenderer != null && baldi.spriteRenderer.Length > 0 && baldi.spriteRenderer[0] != null)
                {
                    SpriteRenderer sr0 = baldi.spriteRenderer[0];
                    if (_ctestVanilla == null && sr0.sprite != null) _ctestVanilla = sr0.sprite;
                    string variant = _cmd.Length > 5 ? _cmd.Substring(5).Trim('_') : "";
                    if (_ctestSprite == null)
                    {
                        if (variant == "vanrecreate" && _ctestVanilla != null)
                        {
                            _ctestSprite = Sprite.Create(_ctestVanilla.texture, _ctestVanilla.rect, _ctestVanilla.pivot, _ctestVanilla.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                            _ctestSprite.name = "ct_vanrecreate";
                        }
                        else if (variant == "our166" || variant == "our32")
                        {
                            string path = Path.Combine(Path.GetDirectoryName(typeof(GeneticsPlusPlugin).Assembly.Location), "Reskin", "characters", "Baldi", "normal.png");
                            if (File.Exists(path))
                            {
                                byte[] data = File.ReadAllBytes(path);
                                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                                tex.LoadImage(data, false);
                                tex.wrapMode = TextureWrapMode.Clamp;
                                tex.filterMode = FilterMode.Bilinear;
                                float ppu = variant == "our32" ? 32f : tex.height / 8f;
                                _ctestSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
                                _ctestSprite.name = "ct_" + variant;
                            }
                        }
                    }
                    if (_ctestSprite != null) sr0.sprite = _ctestSprite;
                }

                if (!_camsLogged)
                {
                    _camsLogged = true;
                    foreach (Camera c in Camera.allCameras)
                    {
                        GeneticsPlusPlugin.Log.LogInfo("[Cam] " + c.name + " depth=" + c.depth + " mask=0x" + c.cullingMask.ToString("X") + " pos=" + c.transform.position + " fwd=" + c.transform.forward + " fov=" + c.fieldOfView + " near=" + c.nearClipPlane + " far=" + c.farClipPlane + " target=" + (c.targetTexture != null ? c.targetTexture.name : "none") + " enabled=" + c.enabled);
                    }
                }
            }

            _logTimer += Time.unscaledDeltaTime;
            if (_logTimer > 1f)
            {
                _logTimer = 0f;
                SpriteRenderer sr = (baldi.spriteRenderer != null && baldi.spriteRenderer.Length > 0) ? baldi.spriteRenderer[0] : null;
                string info = "sr.sprite=" + (sr != null && sr.sprite != null ? sr.sprite.name : "null") + " enabled=" + (sr != null && sr.enabled) + " visible=" + (sr != null && sr.isVisible);
                PlayerManager pm2 = cgm.GetPlayer(0);
                string pinfo = pm2 != null ? " ptPos=" + pm2.transform.position + " ptFwd=" + pm2.transform.forward : " pt=null";
                GameCamera cam2 = cgm.GetCamera(0);
                string cinfo = cam2 != null ? " camPos=" + cam2.transform.position + " camFwd=" + cam2.transform.forward : " cam=null";
                string sinfo = "-";
                if (sr != null)
                {
                    Camera cc = HarmonyReflection.GetField<Camera>(cam2, "camCom");
                    sinfo = " srT=" + sr.transform.position + " bndC=" + sr.bounds.center + " bndS=" + sr.bounds.size + " layer=" + sr.gameObject.layer + " active=" + sr.gameObject.activeInHierarchy + " camMask=" + (cc != null ? cc.cullingMask : 0) + " mainMask=" + (Camera.main != null ? Camera.main.cullingMask : 0);
                }
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] cmd=" + _cmd + " baldiPos=" + baldi.transform.position + " " + info + pinfo + cinfo + sinfo);
            }
        }

        private void SkipIntro()
        {
            BaseGameManager bgm = BaseGameManager.Instance;
            if (bgm == null || bgm.Ec == null) { GeneticsPlusPlugin.Log.LogInfo("[DebugView] skip: no ec yet"); return; }

            HappyBaldi hb = UnityEngine.Object.FindObjectOfType<HappyBaldi>();
            if (hb != null)
            {
                hb.gameObject.SetActive(false);
                GeneticsPlusPlugin.Log.LogInfo("[DebugView] HappyBaldi deactivated");
            }

            MethodInfo mi = typeof(EnvironmentController).GetMethod("SpawnNPCs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (mi != null)
            {
                try
                {
                    mi.Invoke(bgm.Ec, null);
                    GeneticsPlusPlugin.Log.LogInfo("[DebugView] SpawnNPCs invoked, npcs=" + (bgm.Ec.Npcs != null ? bgm.Ec.Npcs.Count : -1));
                }
                catch (System.Exception ex)
                {
                    GeneticsPlusPlugin.Log.LogWarning("[DebugView] SpawnNPCs failed: " + ex.Message);
                }
            }
        }
    }
}
#endif






