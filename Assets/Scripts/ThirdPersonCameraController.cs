using System;
using Unity.Cinemachine;
using UnityEngine;

public class ThirdPersonCameraController : MonoBehaviour
{

    
    [Header("Componentes")]
    [SerializeField] private GameInput gameInput;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform followTarget; 
    [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.44f, 0f);

    
    [Header("Camera Settings")]
    [SerializeField] [Range(0.1f,10f)] private float mouseLookSensitivity = 1;
    [SerializeField] [Range(0.1f,10f)] private float controllerLookSensitivity = 1;
    [SerializeField] [Range(0.01f,1f)]private float lookSmoothness = 0.05f;   
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;
    [SerializeField, ReadOnly] private float pitchInput = 0f;
    [SerializeField, ReadOnly] private float yawInput = 0f;

  
    [SerializeField] private bool enablePitch;
    [SerializeField] private bool enableYaw;

    [Header("Camera Status")]
    [SerializeField, ReadOnly] private float currentLookSensitivity;
    [SerializeField, ReadOnly] private float currentPitch;
    [SerializeField, ReadOnly] private float currentYaw;
    [SerializeField, ReadOnly] private float pitchVelocity;
    [SerializeField, ReadOnly] private float yawVelocity;


    // Usados pelo teste FPS: recuo da arma e desaceleração da mira.
    public float LookScale { get; set; } = 1f;
    // Escolhas do jogador no menu. Multiplicam a sensibilidade do Inspector.
    public float MouseScale { get; set; } = 1f;
    public float GamepadScale { get; set; } = 1f;
    public bool InvertY { get; set; }
    public Transform Pivot => cameraPivot;
    public Vector2 LookDelta { get; private set; }
    private Vector2 recoilOffset;
    private Vector2 recoilTarget;

    // pitch e yaw em graus. O tranco volta sozinho ao centro.
    public void AddRecoil(float pitchUp, float yaw) => recoilTarget += new Vector2(-pitchUp, yaw);

    // Ajuste fino da assistência de mira (graus).
    public void Nudge(float pitch, float yaw)
    {
        pitchInput = Mathf.Clamp(pitchInput + pitch, minPitch, maxPitch);
        yawInput += yaw;
    }

    private void Start()
    {
        currentPitch = pitchInput;
        currentYaw = yawInput;
    }

    private void LateUpdate()
    {
        FollowTarget(); 
        if (Time.deltaTime <= 0f) return; // pausado: SmoothDamp com tempo zero gera valores inválidos
        GetLookInput();
        HandleCameraLook();
    }


    private void FollowTarget()
    {
        
        cameraPivot.position = followTarget.position + pivotOffset;
        
    }
    
    
    private void GetLookInput()
    {

        if (gameInput.LookIsFromMouse)
        {
            currentLookSensitivity = mouseLookSensitivity * MouseScale;
        }
        else
        {
            currentLookSensitivity = controllerLookSensitivity * GamepadScale * Time.deltaTime;
        }
        
        Vector2 lookInput = gameInput.LookInput * (currentLookSensitivity * LookScale);
        if (InvertY) lookInput.y = -lookInput.y;
        LookDelta = lookInput;
        
        if (enablePitch)
        {
            pitchInput += lookInput.y;
            pitchInput = Mathf.Clamp(pitchInput, minPitch, maxPitch);
        }

        if (enableYaw)
        {
            yawInput += lookInput.x ;
        }
   
        
        
    }
    

    private void HandleCameraLook()
    {

   
        currentPitch = Mathf.SmoothDamp(currentPitch, pitchInput, ref pitchVelocity, lookSmoothness);
        currentYaw = Mathf.SmoothDamp(currentYaw, yawInput, ref yawVelocity, lookSmoothness);
     
        
        // O desvio lateral volta mais rápido que o vertical: a mira sobe, mas não passeia.
        recoilTarget.x = Mathf.Lerp(recoilTarget.x, 0f, 1f - Mathf.Exp(-9f * Time.deltaTime));
        recoilTarget.y = Mathf.Lerp(recoilTarget.y, 0f, 1f - Mathf.Exp(-14f * Time.deltaTime));
        recoilOffset = Vector2.Lerp(recoilOffset, recoilTarget, 1f - Mathf.Exp(-35f * Time.deltaTime));

        Quaternion lookRotation = Quaternion.Euler(currentPitch + recoilOffset.x, currentYaw + recoilOffset.y, 0);
        
            
        cameraPivot.rotation = lookRotation;

    }


    
    

}
