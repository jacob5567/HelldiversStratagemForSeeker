namespace HelldiversStratagemForSeeker.Tests
{
    // Game names the scenarios use.
    internal static class GameNames
    {
        // DebugToolkit's command that turns the player into another body on the spot (master.TransformBody). It also
        // changes the body the player respawns as, so the scenarios switch back.
        public const string SpawnAs = "spawn_as";

        public const string Seeker = "SeekerBody";
        public const string Commando = "CommandoBody";
    }

    // What the panel is expected to show.
    internal static class Texts
    {
        public const string Header = "STRATAGEMS";
        // SEEKER_SPECIAL_NAME in English, uppercased.
        public const string MeditateName = "MEDITATE";
        public const string Ready = "Ready";
        public const string CooldownPrefix = "Cooldown ";
    }
}
