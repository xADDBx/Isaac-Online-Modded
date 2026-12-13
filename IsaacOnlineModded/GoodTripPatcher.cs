using System;
using System.Collections.Generic;
using System.IO;

namespace IsaacModInstaller {
    // GoodTrip caches Isaac.GetPlayer(0) once and only refreshes it when the map key is pressed for the first time.
    // If a remote player is removed while the map is open (online desync, player leaves), the cached entity is
    // invalidated by the game and the next HasTrinket() call on it crashes isaac-ng.exe with an access violation.
    // Refresh the reference every frame and stop drawing when there is no valid player.
    public static class GoodTripPatcher {
        private const string Marker = "-- IsaacOnlineModded: refresh the cached player every frame";
        private const string Anchor = "function gt:step()";
        private const string Indent = "    ";

        public static bool IsGoodTrip(string modPath) =>
            File.Exists(GetScriptPath(modPath))
            && File.ReadAllText(GetScriptPath(modPath)).Contains(Anchor, StringComparison.Ordinal);

        public static PatchStatus GetPatchStatus(string modPath) {
            LuaDocument document = LuaDocument.Read(GetScriptPath(modPath));
            int anchorIndex = FindUniqueAnchor(document.Lines);
            if (anchorIndex < 0)
                return PatchStatus.Unsupported;
            return HasGuard(document.Lines, anchorIndex) ? PatchStatus.Patched : PatchStatus.NotPatched;
        }

        public static bool Patch(string modPath) {
            string path = GetScriptPath(modPath);
            LuaDocument document = LuaDocument.Read(path);
            int anchorIndex = FindUniqueAnchor(document.Lines);
            if (anchorIndex < 0)
                throw new InvalidOperationException("The installed GoodTrip version is missing a unique patch location.");
            if (HasGuard(document.Lines, anchorIndex))
                return false;

            document.Lines.InsertRange(anchorIndex + 1, [
                Indent + Marker,
                Indent + "player = Isaac.GetPlayer(0)",
                Indent + "if player == nil then return end",
            ]);
            document.Write(path);
            return true;
        }

        private static bool HasGuard(IReadOnlyList<string> lines, int anchorIndex) =>
            anchorIndex + 1 < lines.Count
            && lines[anchorIndex + 1].Trim() == Marker;

        private static int FindUniqueAnchor(IReadOnlyList<string> lines) {
            int index = -1;
            for (int i = 0; i < lines.Count; i++) {
                if (lines[i].Trim() != Anchor)
                    continue;
                if (index >= 0)
                    return -1;
                index = i;
            }
            return index;
        }

        private static string GetScriptPath(string modPath) =>
            Path.Combine(modPath, "scripts", "gtrep.lua");
    }
}
