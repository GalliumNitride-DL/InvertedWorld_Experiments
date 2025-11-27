using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using DLFC;
using UnityEngine;

/// <summary>
/// This script maps the position of the player (on 2D plane) to a cylindrical surface
/// The player moves at a constant speed on the axial direction, while the tangent speed is also constant but can be positive or negative, imitating a zig-zag movement up the cylinder
/// </summary>
public class CylinderLineMapper : MonoBehaviour
{
    //[SerializeField] private Transform cylinderDirectionTransform; // assign so that its local Y axis is the height direction of the cylinder
    [SerializeField] private Line player; // player transform. Only X and Z are considered for delta movement
    [SerializeField] private Vector3 playerSpeedAlong; // the axis on which the player's actual movement is constant, we align its delta pos with the delta pos on the cylinder's height direction
    [SerializeField] private Transform mappedPlayerTransform; // visual representation of the player on the cylinder
    [SerializeField] private float cylinderRadius = 5f;

    [SerializeField] private Vector3 playerReferencePos; // player delta pos is actual player's world pos - this, should be set to player's desired start pos
    [SerializeField] private Transform cylinderReferenceTransform; // the origin of the cylinder mapping, should be at cylinder center, assign so that its local Y axis is the height direction of the cylinder
    
    [SerializeField] [Range(0f, 360f)] private float initialPlayerAngleDegrees = 0f; // initial angle of the player on the cylinder, relative to cylinderReferenceTransform's local fwd

    [HideInInspector] public float playerAngleDegreesOffset; // offsets the player's angle on the cylinder, set by external scripts to TP the player

    [SerializeField] private CylinderLineHead cylinderLineHead;

    private bool engageFlag = true;

    private bool prepareTermination = false;
    private Vector3 previousMappedTransformUp;

    public void PrepareTermination()
    {
        prepareTermination = true;
    }

    public void Engage()
    {
        engageFlag = true;
    }

    public void DisEngage()
    {
        engageFlag = false;
    }

    /// <summary>
    /// Projects target vector along direction vector
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Vector3 ProjectAlong(Vector3 target, Vector3 direction) => Vector3.Dot(target, direction) / direction.sqrMagnitude * direction;

    /// <summary>
    /// Projects target vector onto plane defined by plane normal
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Vector3 ProjectOntoPlane(Vector3 target, Vector3 planeNormal) => target - ProjectAlong(target, planeNormal);

    private void UpdateTransformMap()
    {
        var playerActualDelta = player.transform.position - playerReferencePos;
        // exliminate Y component
        playerActualDelta = ProjectOntoPlane(playerActualDelta, Vector3.up);
        var playerAlongDelta = ProjectAlong(playerActualDelta, playerSpeedAlong);
        var playerTangentDelta = playerActualDelta - playerAlongDelta;
        var playerAlongDistance = playerAlongDelta.magnitude;
        var playerTangentDistance = playerTangentDelta.magnitude;

        // the vector playertangentdelta must be perpendicular to playerspeedalong, thus its magnitude is the arc length on the cylinder surface
        var playerAngleDeltaRad = playerTangentDistance / cylinderRadius;
        var playerAngleDeltaSign = Vector3.Cross(playerSpeedAlong, playerTangentDelta).y >= 0f ? 1f : -1f;
        playerAngleDeltaRad *= playerAngleDeltaSign;
        var playerAlongSign = Vector3.Dot(playerSpeedAlong, playerAlongDelta) >= 0f ? 1f : -1f;
        playerAlongDistance *= playerAlongSign;

        var totalPlayerAngleRad = (initialPlayerAngleDegrees + playerAngleDegreesOffset) * Mathf.Deg2Rad + playerAngleDeltaRad;
        
        // compute mapped player pos
        var cylinderUp = cylinderReferenceTransform.up;

        var radialDir = (Quaternion.AngleAxis(totalPlayerAngleRad * Mathf.Rad2Deg, cylinderUp) * cylinderReferenceTransform.forward).normalized; // vector pointing from cylinder center to player pos on XZ plane
        var mappedPlayerPos = cylinderReferenceTransform.position + cylinderUp * playerAlongDistance + radialDir * cylinderRadius;

        mappedPlayerTransform.position = mappedPlayerPos;
        mappedPlayerTransform.rotation = Quaternion.LookRotation(cylinderUp, radialDir);
    }

    private void Update()
    {
        if (engageFlag)
        {
           UpdateTransformMap();

            if (prepareTermination)
            {
                // if we crossed the cylinder ref's forward direction, we terminate mapping
                var cross1 = Vector3.Cross(previousMappedTransformUp, new Vector3(0f, 1f, 0f));
                var cross2 = Vector3.Cross(mappedPlayerTransform.up, new Vector3(0f, 1f, 0f));
                if (Vector3.Dot(cross1, cross2) < 0f)
                {
                    engageFlag = false; // terminate
                    prepareTermination = false;

                    PostTermination();
                }
            }

            previousMappedTransformUp = mappedPlayerTransform.up;
        }
    }

    private void PostTermination()
    {
        // teleport player to the mapped transform position
        player.GoOffset(mappedPlayerTransform.position - player.transform.position);
        player.Skin.EndFly();
        cylinderLineHead.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        GameController.Instance.OnStateChange.AddListener(OnGameStateChange, Priority.Monitor);
    }

    private void OnDisable()
    {
        GameController.Instance.OnStateChange.RemoveListener(OnGameStateChange, Priority.Monitor);
    }

    private void OnGameStateChange(GameStateChangeEventArgs e)
    {
        if (e.canceled) { return; }
        prepareTermination = false;
        engageFlag = true;

        cylinderLineHead.ClearHeads();
    }

}
