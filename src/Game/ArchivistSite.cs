using System;

namespace GungeonLegacy {
// Coordinates relative to Gungeon_Foyer, never to a player or a side room.
internal static class ArchivistSite {
    internal static bool Choose(Func<int,int,bool> freeCell, Func<int,int,bool> clearOfActors,
                                out int x, out int y) {
        int[,] sites = { {40,9}, {35,8}, {40,6} };
        for (int i=0; i<sites.GetLength(0); i++) {
            x=sites[i,0]; y=sites[i,1];
            bool clear=true;
            for (int dx=-2; dx<=2 && clear; dx++)
                for (int dy=-1; dy<=1; dy++)
                    if (!freeCell(x+dx,y+dy)) { clear=false; break; }
            if (clear && clearOfActors(x,y)) return true;
        }
        x=y=0;
        return false;
    }
}
}
