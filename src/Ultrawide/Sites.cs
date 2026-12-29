using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using UnityEngine;

namespace NeonInfernoUltrawide
{
    /// Places in the game that hard-code "just outside the 16:9 frame".
    internal static class Sites
    {
        // Tipo+Aninhado:metodo:pontos   X = obj.x = ...   F = startX/origX/startLocalX = ...   I = Instantiate(prefab, pos)
        private static readonly string[] Spawns =
        {
            "ArmoredSecurityTank+EnterScreen:enter:X","B3TMotorcycle+ComeOnscreen:enter:F","BBMinibossEvent+MinibossFight:update:I",
            "BSNYPDTankEvent+PyroFight:update:I","Boss1Controller+PhaseOne:update:I","Boss2Controller+Intro:update:I",
            "CMFogStageController:SpawnSwordsman:I","CMFogStageController:SpawnGunman:I","CMFogStageController:SpawnGirl:I",
            "CTAscensionController+HeliFight:update:I","CTEEndFightEvent:SpawnOperativeBG:I","CTEEndFightEvent:SpawnAST:I",
            "CTERobodogSpawner:SpawnRobodog:I","CTLSpiderEvent+SpiderFight:update:I","CTLSpiderEvent+SpiderFight:SpawnOperativeBG:I",
            "CptVos+FGOverheatDash:update:X","CptVos+BGProjectileDance:update:I","HPLoungeController+IntroduceMiniboss:update:I",
            "HologramParkMinibossEvent+LockScreenAndWait:update:I","HotelSpiderEvent:FixedUpdate:I","JetpackSoldier+EnterScreenInFG:enter:X",
            "LoungeController+RestaurantArea:update:I","MetroBGFlyingCarSpawner:SpawnFlyingCar:I","NYPDCarrierDrone+NavigateToPosition:enter:X",
            "NYPDDestroyer+Intro:enter:X","NYPDFlyingBiker+ComeIn:enter:F","NYPDGunnerDrone+NavigateToPosition:enter:X","NYPDHeavy+BoostToPlayer:enter:X",
            "NYPDHeavyEvent:FixedUpdate:I","NYPDHeavyEvent:SpawnDog:I","NYPDRobodog+RunIntoStage:update:X","NYPDSniper+RollIntoScreen:enter:X",
            "NYPDTankBG+EnterScreenIntro:enter:X","NYPDTankFG+Intro:enter:X","POEntranceTypes.JumpIntoScreen:enter:X",
            "POEntranceTypes.MetroTrain_FlyIntoStage:enter:F","POEntranceTypes.RollIntoScreen:enter:X","POEntranceTypes.RunOnscreen:enter:X",
            "PangaeaAirshipDistant+ComeIntoScreen:enter:XF","PangaeaDragonfly+FlyInFromSide:enter:XF","PangaeaElite+AirEntrance:enter:X",
            "PangaeaHeavyEvent+WaitForCamera:update:I","PangaeaHeavyEvent+WaitForCamera:SpawnBGYakuza:I","PangaeaOperative+FlyIntoScreen:enter:X",
            "PangaeaOperativeBG+Dash:enter:F","PangaeaWalker+JumpAndLandIntro:enter:X","PoliceDroneArm+Intro:enter:XF",
            "PoliceEscapeController+HelicopterWave:enter:I","PoliceEscapeController+HelicopterWave:update:I","PoliceEscapeController+CityscapeScroll:SpawnBGGunnerDroneWave:I",
            "PoliceEscapeController+DragonflyFight:update:I","PoliceEscapeController+MinibossFight:update:I","PoliceEscapeController:SpawnFlyingBiker:I",
            "PoliceHelicopterBG+FlyInFromSide:enter:F","PoliceOfficerBG+DodgeEntrance:StartDodge:X","SecurityRobot+AppearFromSide:enter:X",
            "SecurityRobotEvent:SpawnSecurityBot:I","SimpleCivFlyingCarSpawner:SpawnCivCar:I","SimpleBGFlyingCarSpawner:SpawnFlyingCar:I",
            "TutorialBGEvent+EnterBGPolice:update:I","TutorialDeflectEvent+DronesComeIn:SpawnBGDrone:I","WindowedAreaController:FixedUpdate:I",
            "WindowedAreaController:SpawnHandsUpFGYakuza:I","YakuzaGirlBG+RunOntoScreen:enter:X","YakuzaGunman+ClimbAppear:enter:X","YakuzaGunman+HandsUpWalk:enter:X",
            "YakuzaGunmanBG:Start:X","YakuzaHeavy:Start:X","YakuzaHeavyFGEvent:FixedUpdate:I","PSHNYPDHeavyEvent+OpenDoors:update:I",
            "CTPFirefightEvent+Firefight:SpawnAlliedFGYakuza:I","HPElevatorController+VersusNYPDHeavy:enter:I",
        };

        // Tipo:metodo:constante:funcao   (L/R escolhido pelo sub/add seguinte quando funcao = Side)
        private static readonly string[] Consts =
        {
            "PlayerController:FixedUpdate:3.5333333:Player","PlayerMotorcycle:FixedUpdate:3.5333333:Side","Crosshair:UpdateLogic:3.3:Cross",
            "Civilian:FixedUpdate:4.6:Side","CivilianCar:FixedUpdate:3.5333333:Side","HighwayBarrier:FixedUpdate:3.5333333:Side","FCMineBarrier:FixedUpdate:3.5333333:Side",
            "FGPost:Update:8:Side",
            // enemies and bosses aim, stop and turn round over the whole wide frame, not over its 16:9 middle
            "YakuzaGirlBG+RunOffscreen:update:5:Side","PangaeaBGIndicator:Update:3.0666666:Side",
            "PoliceOfficerBG+AirDashToPlayer:enter:3.5333333:Max","PoliceOfficerBG+AirDashToPlayer:enter:2.3333333:Wide",
            "PoliceHelicopterBG+FlyInFromSide:enter:1.75:Wide","NYPDTankBG+EnterScreenIntro:update:1.3333334:Wide","NYPDHDrone:Start:2.8:Wide",
            "PoliceDrone+ChangePosition:enter:2.1333334:Wide","NYPDCarrierDrone+RiseUp:enter:2.9333334:Wide","CVCapsuleDrone+CapsuleForm:update:3.5333333:Side",
            "YakuzaHeavy+IdleAndAim:enter:2.6666667:Side","YakuzaHeavy+Jump:enter:1.8666667:Side","SecurityRobot+AppearFromSide:update:2.2666667:Max",
            "SecurityRobot+WalkABit:enter:2.6666667:Side","PangaeaHeavy+Idle:update:1.8666667:Max","PangaeaHeavy+Jump:update:1.8666667:Max",
            "PangaeaOperative+FlyIntoScreen:enter:2.0083334:Wide","PangaeaOperative+FlyIntoScreen:enter:2.2666667:Wide","PangaeaWalker+Dash:update:1.8666667:Wide",
            "ManiacOda+AerialToBG:update:2.3333333:Wide","ManiacOda+BGEvade:enter:2.3333333:Wide","CptVos+FGVerticalBeams:update:2.7:Wide",
            "B2Mech+EyeLaser:update:3.1333334:Wide","NYPDFlyingBiker+ComeIn:enter:1.2:Wide","DonVenatori+FGBGDeath:update:2.9333334:Side",
"MeshScroller:Start:3.5333333:Max","ButtonPrompt:Update:7.0666666:Side",
            
        };

        // "player walked past the exit": must not fire while the camera is still held behind (fight not finished)
        private static readonly string[] Exits = { "BBOutroEvent", "CMLowerStageOutro", "WalkOffscreenTransition", "HPLExitDoor" };

        private static void ExitEdit(ILContext il, string unused)
        {
            for (int i = 1; i < il.Instrs.Count; i++)
            {
                var c = il.Instrs[i];
                if (!Calls(c, "get_x", null) || !(c.Previous.OpCode.Name.StartsWith("ldloc"))) continue;
                After(il, i, nameof(View.LogicalX));
                return;
            }
        }

        // The edits go through MonoMod IL hooks: they keep the original try/finally and branch layout intact
        // (Harmony transpilers send some "leave" jumps to the wrong place, e.g. in PlayerMotorcycle.FixedUpdate).
        private static readonly List<ILHook> hooks = new List<ILHook>();

        private static Dictionary<string, OpCode> longOps;
        /// short jumps could overflow once code is added
        private static void Long(ILContext il)
        {
            if (longOps == null)
                longOps = typeof(OpCodes).GetFields().Select(x => (OpCode)x.GetValue(null)).Where(o => o.OperandType == OperandType.InlineBrTarget).ToDictionary(o => o.Name);
            foreach (var x in il.Instrs) if (x.OpCode.OperandType == OperandType.ShortInlineBrTarget) x.OpCode = longOps[x.OpCode.Name.Replace(".s", "")];
        }

        private static MethodInfo Find(string type, string method)
        {
            var t = typeof(PlayerController).Assembly.GetType(type);
            return t == null ? null : AccessTools.GetDeclaredMethods(t).FirstOrDefault(m => m.Name == method && m.GetMethodBody() != null);
        }

        public static void Apply()
        {
            int ok = 0, bad = 0;
            void Do(string s, string type, string method, Action<ILContext> edit)
            {
                hits = 0;
                try
                {
                    var m = Find(type, method);
                    if (m == null) { Plugin.Log.LogWarning("Nao encontrado / not found: " + s); bad++; return; }
                    hooks.Add(new ILHook(m, il => { Long(il); edit(il); }));
                    if (hits == 0) { Plugin.Log.LogWarning("Sem efeito / no effect: " + s); bad++; } else ok++;
                }
                catch (Exception e) { Plugin.Log.LogWarning(s + ": " + e.Message); bad++; }
            }
            foreach (var s in Spawns) { var p = s.Split(':'); Do(s, p[0], p[1], il => SpawnEdit(il, p[2])); }
            foreach (var s in Consts) { var p = s.Split(':'); Do(s, p[0], p[1], il => ConstEdit(il, float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), p[3])); }
            foreach (var s in Exits) Do(s, s, "FixedUpdate", il => ExitEdit(il, s));
            Plugin.Log.LogInfo("Pontos ajustados / patched sites: " + ok + (bad > 0 ? ", ignorados / skipped: " + bad : ""));
        }

        private static int hits;

        private static bool Calls(Instruction c, string name, string type) =>
            (c.OpCode == OpCodes.Call || c.OpCode == OpCodes.Callvirt) && c.Operand is Mono.Cecil.MethodReference m && m.Name == name && (type == null || m.DeclaringType.Name == type);

        private static Instruction Helper(ILContext il, Type t, string name) => il.IL.Create(OpCodes.Call, il.Import(AccessTools.Method(t, name)));

        private static void After(ILContext il, int i, string fn) { il.Instrs.Insert(i + 1, Helper(il, typeof(View), fn)); hits++; }

        /// inserts before the instruction at i; jumps that pointed to it now run the inserted code first
        private static void Before(ILContext il, int i, params Instruction[] add)
        {
            var at = il.Instrs[i];
            foreach (var x in il.Instrs)
            {
                if (x.Operand is ILLabel l && l.Target == at) l.Target = add[0];
                else if (x.Operand is ILLabel[] ls) foreach (var k in ls) if (k.Target == at) k.Target = add[0];
            }
            for (int n = 0; n < add.Length; n++) il.Instrs.Insert(i + n, add[n]);
            hits++;
        }

        private static void SpawnEdit(ILContext il, string f)
        {
            for (int i = 0; i < il.Instrs.Count; i++)
            {
                var c = il.Instrs[i];
                if (f.Contains("X") && Calls(c, "set_x", null)) { Before(il, i, Helper(il, typeof(View), nameof(View.Edge))); i++; }
                else if (f.Contains("I") && Calls(c, "Instantiate", "PrefabManager"))
                {
                    var ps = ((Mono.Cecil.MethodReference)c.Operand).Parameters;
                    if (ps.Count == 2 && ps[1].ParameterType.Name == "Vector3") { Before(il, i, Helper(il, typeof(View), nameof(View.EdgeV))); i++; }
                    else if (ps.Count == 3 && ps[1].ParameterType.Name == "Vector3")
                    {
                        // (prefab, pos, rot): rot is on top of the stack
                        Before(il, i, Helper(il, typeof(Sites), nameof(PushRot)), Helper(il, typeof(View), nameof(View.EdgeV)), Helper(il, typeof(Sites), nameof(PopRot)));
                        i += 3;
                    }
                }
                else if (f.Contains("F") && c.OpCode == OpCodes.Stfld && c.Operand is Mono.Cecil.FieldReference fi && fi.FieldType.Name == "Single" && (fi.Name == "startX" || fi.Name == "origX" || fi.Name == "startLocalX"))
                { Before(il, i, Helper(il, typeof(View), nameof(View.Edge))); i++; }
            }
        }
        private static Quaternion rot;
        public static void PushRot(Quaternion q) { rot = q; }
        public static Quaternion PopRot() => rot;

        private static void ConstEdit(ILContext il, float value, string kind)
        {
            for (int i = 0; i + 1 < il.Instrs.Count; i++)
            {
                var c = il.Instrs[i];
                if (c.OpCode != OpCodes.Ldc_R4 || Mathf.Abs((float)c.Operand - value) > 1e-4f) continue;
                bool sub = il.Instrs[i + 1].OpCode == OpCodes.Sub, add = il.Instrs[i + 1].OpCode == OpCodes.Add;
                if (kind == "Player" && (sub || add))
                {
                    // stack: k  ->  Player*(k, this)
                    After(il, i, sub ? nameof(View.PlayerLeft) : nameof(View.PlayerRight));
                    il.Instrs.Insert(i + 1, il.IL.Create(OpCodes.Ldarg_0));
                }
                else if (kind == "Side" && (sub || add)) After(il, i, sub ? nameof(View.Left) : nameof(View.Right));
                else if (kind == "Wide") After(il, i, nameof(View.Spread));
                else if (kind == "Max") After(il, i, nameof(View.Far));
                else if (kind == "Cross")
                {
                    // num = 3.3f; num2 = 0f - num;
                    After(il, i, nameof(View.CrossRight));
                    for (int j = i + 2; j < il.Instrs.Count; j++)
                        if (il.Instrs[j].OpCode == OpCodes.Sub || il.Instrs[j].OpCode == OpCodes.Neg) { After(il, j, nameof(View.CrossLeft)); break; }
                }
            }
        }
    }
}
