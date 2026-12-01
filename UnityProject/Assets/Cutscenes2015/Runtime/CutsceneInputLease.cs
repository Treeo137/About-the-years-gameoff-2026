using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameOff.Cutscenes2015
{
    // Compatibility lock for the saved pre-bridge version. Only restores states
    // captured by this lease; the story bridge remains the owner of story flags.
    public sealed class CutsceneInputLease : IDisposable
    {
        private readonly Dictionary<Behaviour, bool> states = new Dictionary<Behaviour, bool>();
        private readonly Rigidbody2D playerBody;
        private readonly bool simulated;

        public CutsceneInputLease(PlayerMovement2D player, Behaviour[] extraInputs)
        {
            Block(player);
            if (player != null)
            {
                Block(player.GetComponent<PlayerInteractor2D>());
                playerBody = player.GetComponent<Rigidbody2D>();
                if (playerBody != null)
                {
                    simulated = playerBody.simulated;
                    playerBody.velocity = Vector2.zero;
                    playerBody.simulated = false;
                }
            }
            foreach (InventoryUI input in UnityEngine.Object.FindObjectsOfType<InventoryUI>()) Block(input);
            // Auto triggers stay subscribed while waiting for completion. Their
            // bridge guard prevents new dialogue during the presentation.
            foreach (StoryMusicInputController input in UnityEngine.Object.FindObjectsOfType<StoryMusicInputController>()) Block(input);
            foreach (SceneExitTrigger input in UnityEngine.Object.FindObjectsOfType<SceneExitTrigger>()) Block(input);
            foreach (StoryExitInteraction input in UnityEngine.Object.FindObjectsOfType<StoryExitInteraction>()) Block(input);
            if (extraInputs != null) foreach (Behaviour input in extraInputs) Block(input);
        }

        private void Block(Behaviour input)
        {
            if (input == null || states.ContainsKey(input)) return;
            states.Add(input, input.enabled);
            input.enabled = false;
        }

        public void Dispose()
        {
            if (playerBody != null)
            {
                playerBody.velocity = Vector2.zero;
                playerBody.simulated = simulated;
            }
            foreach (KeyValuePair<Behaviour, bool> state in states)
                if (state.Key != null) state.Key.enabled = state.Value;
            states.Clear();
        }
    }
}
