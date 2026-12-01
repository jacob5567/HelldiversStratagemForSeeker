using EntityStates.Seeker;
using RoR2;
using RoR2.Skills;
using UnityEngine;

namespace HelldiversStratagemForSeeker
{
    // Reads one body's Meditate state each frame, without changing anything. The body's components are cached and looked
    // up again only when the body changes.
    //
    // Read-only: never call SeekerController.RandomizeMeditationInputs (draws from Random and sends a Command), the
    // meditationInputStep setter (sends a Command), any Cmd*/CallCmd*/Rpc* method, UpdatePetalsUI or the *Server methods;
    // never write meditationStepAndSequence, meditationUIDirty, Meditate.fixedAge, GenericSkill.temporaryCooldownPenalty
    // or CharacterMaster.seekerChakraGate; never call Meditate.OnEnter/Update/OnExit/UpdateUI or raise
    // Meditate.meditateOutcome (subscribing is fine).
    internal sealed class MeditationReader
    {
        public const int SequenceLength = 5;
        // Directions as SeekerController encodes them.
        public const int Up = 0;
        public const int Down = 1;
        public const int Right = 2;
        public const int Left = 3;

        private const string WeaponMachineName = "Weapon";

        private GameObject cachedObject;
        private CharacterBody body;
        private SeekerController seeker;
        private EntityStateMachine weapon;

        public readonly int[] Directions = new int[SequenceLength];

        // A Seeker whose Special is Meditate (not Palm Blast, and not overridden by an item such as Heresy).
        public bool HasMeditate { get; private set; }
        public bool Meditating { get; private set; }
        // How many arrows have been entered, 0 to 5.
        public int Step { get; private set; }
        // The share of Meditate's time limit still left, 1 to 0.
        public float TimeLeft { get; private set; }
        // All five entered; the state is playing its success animation before it ends.
        public bool Succeeded { get; private set; }
        // Still timing input: not yet succeeded, timed out or cancelled.
        public bool TakingInput { get; private set; }
        public bool Ready { get; private set; }
        // Seconds until Meditate is ready, as the game's skill icon counts them.
        public float CooldownSeconds { get; private set; }
        // How far the recharge has come, 0 to 1 (1 when ready).
        public float Recharged { get; private set; }
        // Tranquility stacks: the chakra gates opened, 0 to 7.
        public int Gates { get; private set; }
        public Sprite Icon { get; private set; }
        public string NameToken { get; private set; }
        public CharacterBody Body => body;
        public Meditate State { get; private set; }

        public void Read(GameObject target)
        {
            if (target != cachedObject)
            {
                cachedObject = target;
                body = target ? target.GetComponent<CharacterBody>() : null;
                seeker = target ? target.GetComponent<SeekerController>() : null;
                weapon = seeker ? EntityStateMachine.FindByCustomName(target, WeaponMachineName) : null;
            }

            GenericSkill special = body && body.skillLocator ? body.skillLocator.special : null;
            SkillDef skillDef = special ? special.skillDef : null;
            HasMeditate = seeker && weapon && skillDef && skillDef == seeker.meditateSkillDef;
            State = HasMeditate ? weapon.state as Meditate : null;
            Meditating = State != null;
            if (!HasMeditate)
            {
                Clear();
                return;
            }

            Icon = skillDef.icon;
            NameToken = skillDef.skillNameToken;
            Gates = body.GetBuffCount(DLC2Content.Buffs.ChakraBuff);

            // The same sums as the game's SkillIcon: a cooldown sped up by items counts down faster.
            float rechargeRate = special.rechargeRate;
            Ready = special.stock > 0;
            CooldownSeconds = Ready || rechargeRate <= 0f ? 0f : special.cooldownRemaining / rechargeRate;
            // finalRechargeInterval is the cached interval cooldownRemaining counts down from (a field, publicized).
            float interval = special.finalRechargeInterval;
            Recharged = Ready || interval <= 0f ? 1f : Mathf.Clamp01(special.rechargeStopwatch / interval);

            if (Meditating)
            {
                // Read the array each frame: the Command and the Rpc that carry it replace the reference.
                sbyte[] stepAndSequence = seeker.meditationStepAndSequence;
                Step = Mathf.Clamp(stepAndSequence[0], 0, SequenceLength);
                for (int i = 0; i < SequenceLength; i++)
                {
                    Directions[i] = stepAndSequence[i + 1];
                }
                Succeeded = State.meditationSuccess;
                TakingInput = !State.meditationWrapUp;
                TimeLeft = State.duration > 0f ? Mathf.Clamp01(1f - State.fixedAge / State.duration) : 0f;
            }
            else
            {
                Step = 0;
                Succeeded = false;
                TakingInput = false;
                TimeLeft = 0f;
            }
        }

        private void Clear()
        {
            Meditating = false;
            Step = 0;
            Succeeded = false;
            TakingInput = false;
            TimeLeft = 0f;
            Ready = false;
            CooldownSeconds = 0f;
            Recharged = 0f;
            Gates = 0;
            Icon = null;
            NameToken = null;
        }

        public string Describe()
        {
            if (!HasMeditate) return "no Meditate on the target body";
            return $"meditating={Meditating} step={Step} sequence=[{string.Join(",", Directions)}] timeLeft={TimeLeft:0.00} " +
                $"takingInput={TakingInput} succeeded={Succeeded} ready={Ready} cooldown={CooldownSeconds:0.0}s recharged={Recharged:0.00} gates={Gates}";
        }
    }
}
