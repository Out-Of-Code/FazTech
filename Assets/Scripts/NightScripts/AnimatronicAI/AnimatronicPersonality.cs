using System.Collections.Generic;
using FazTech.AIDictionary;
using NaughtyAttributes;
using UnityEngine;

[CreateAssetMenu(
    fileName = "New Animatronic Personality",
    menuName = "FazTech/Animatronic Personality"
)]
public class AnimatronicPersonality : ScriptableObject
{
    // GENERAL INFORMATION

    [BoxGroup("General Information")] public GeneralInfo GeneralInfo = new();


    // RULES

    [BoxGroup("Rules/Movement")] public AllowConnection AllowConnection = new();

    [BoxGroup("Rules/Movement")] public AllowBacktrack AllowBacktrack = new();

    [BoxGroup("Rules/Movement")] public AllowEnteringOccupiedRooms AllowEnteringOccupiedRooms = new();

    [BoxGroup("Rules/Movement")] public AllowCenterNavigate AllowCenterNavigate = new();

    [BoxGroup("Rules/Movement")] public AllowCamMove AllowCamMove = new();

    [BoxGroup("Rules/Movement")] public AllowWander AllowWander = new();

    [BoxGroup("Rules/Movement")] public AllowAwayMovement AllowAwayMovement = new();

    [BoxGroup("Rules/Movement")] public AllowIndirectMovement AllowIndirectMovement = new();

    [BoxGroup("Rules/Movement")] public AllowSameRoomMovement AllowSameRoomMovement = new();

    [BoxGroup("Rules/Office")] public AllowOfficeEntry AllowOfficeEntry = new();

    [BoxGroup("Rules/Office")] public AllowOfficeKill AllowOfficeKill = new();

    [BoxGroup("Rules/Office")] public AllowDoorBlock AllowDoorBlock = new();

    [BoxGroup("Rules/Office")] public AllowOfficeAttack AllowOfficeAttack = new();

    [BoxGroup("Rules/Movement")] public AllowProceduralAnimatedMoving AllowProceduralAnimatedMoving = new();

    [BoxGroup("Rules/Movement")] public AllowMovementWhileMoving AllowMovementWhileMoving = new();

    [BoxGroup("Rules/Detection")] public AllowLightDetection AllowLightDetection = new();

    [BoxGroup("Rules/Detection")] public AllowCameraDetection AllowCameraDetection = new();

    [BoxGroup("Rules/Detection")] public AllowAudioDetection AllowAudioDetection = new();

    [BoxGroup("Rules/Detection")] public AllowPlayerDetection AllowPlayerDetection = new();

    [BoxGroup("Rules/Detection")] public AllowPlayerActionInterruption AllowPlayerActionInterruption = new();

    [BoxGroup("Rules/Attacks")] public AllowRemoteAttack AllowRemoteAttack = new();

    [BoxGroup("Rules/Attacks")] public AllowInstantKill AllowInstantKill = new();

    [BoxGroup("Rules/Attacks")] public AllowAttackInterruption AllowAttackInterruption = new();

    [BoxGroup("Rules/Attacks")] public AllowAttackCooldown AllowAttackCooldown = new();

    [BoxGroup("Rules/Attacks")] public AllowMultipleAttacks AllowMultipleAttacks = new();

    [BoxGroup("Rules/Attacks")] public AllowAttackRetreat AllowAttackRetreat = new();

    [BoxGroup("Rules/Attacks")] public AllowPlayerEscape AllowPlayerEscape = new();

    [BoxGroup("Rules/Behavior")] public AllowAwarenessChange AllowAwarenessChange = new();

    [BoxGroup("Rules/Behavior")] public AllowAggressionChange AllowAggressionChange = new();

    [BoxGroup("Rules/Behavior")] public AllowBehaviorEscalation AllowBehaviorEscalation = new();

    [BoxGroup("Rules/Behavior")] public AllowBehaviorDeescalation AllowBehaviorDeescalation = new();

    [BoxGroup("Rules/Behavior")] public AllowPlayerHabitDetection AllowPlayerHabitDetection = new();


    // PREFERENCES

    [BoxGroup("Preferences")] public List<PreferDirection> PreferDirection = new();

    [BoxGroup("Preferences")] public List<PreferFollowing> PreferFollowing = new();

    [BoxGroup("Preferences")] public List<PreferConnection> PreferConnection = new();


    // INTELLIGENCE

    [BoxGroup("Intelligence")] public Intelligence Intelligence = new();
}