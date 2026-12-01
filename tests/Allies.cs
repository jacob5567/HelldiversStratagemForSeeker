using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ModTestRunner;
using RoR2;
using RoR2.CharacterAI;
using UnityEngine;
using UnityEngine.Networking;

namespace HelldiversStratagemForSeeker.Tests
{
    // A drone for the player, so the game shows an ally card: summoned straight in as the player's minion, as a bought
    // one is, its AI off so it stays put, and destroyed at cleanup.
    internal static class Allies
    {
        // Behind the player and above the ground.
        private const float DroneBehind = 2f;
        private const float DroneHeight = 3f;

        public static IEnumerator SummonGunnerDrone(Harness h)
        {
            GameObject prefab = MasterCatalog.FindMasterPrefab(GameNames.GunnerDroneMaster);
            if (!prefab) throw h.Fail($"no {GameNames.GunnerDroneMaster} to summon");
            CharacterBody player = h.Body;
            CharacterMaster drone = new MasterSummon
            {
                masterPrefab = prefab,
                position = player.footPosition - player.transform.forward * DroneBehind + Vector3.up * DroneHeight,
                rotation = player.transform.rotation,
                summonerBodyObject = player.gameObject,
                teamIndexOverride = TeamIndex.Player,
                ignoreTeamMemberLimit = true,
                preSpawnSetupCallback = StandStill,
            }.Perform();
            if (!drone) throw h.Fail($"the {GameNames.GunnerDroneMaster} wasn't summoned");
            h.OnCleanup(() => Remove(drone));
            yield return h.Until(() => drone && drone.GetBody(), $"the summoned {GameNames.GunnerDroneMaster} with a body");
        }

        private static void Remove(CharacterMaster drone)
        {
            if (!drone) return;
            drone.DestroyBody();
            NetworkServer.Destroy(drone.gameObject);
        }

        private static void StandStill(CharacterMaster master)
        {
            foreach (BaseAI ai in master.GetComponents<BaseAI>())
            {
                ai.enabled = false;
            }
        }
    }
}
