using System.Collections.Generic;
using HarmonyLib;
using System.Reflection.Emit;

namespace NOKW.Patches;

[HarmonyPatch(typeof(MessageManager))]
internal class UserCodeLocalSuppressor
{
    [HarmonyPatch(nameof(MessageManager.RpcKillMessage))]
    [HarmonyTranspiler]
    internal static IEnumerable<CodeInstruction> RpcKillMessageTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instr in instructions)
        {
            if (instr.opcode == OpCodes.Brfalse)
            {
                yield return new CodeInstruction(OpCodes.Pop);
                yield return new CodeInstruction(OpCodes.Br, instr.operand);
            }
            else
            {
                yield return instr;
            }
        }
    }
}