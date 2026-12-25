using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


[CreateAssetMenu(fileName = "GameInput", menuName = "Alma/Game Input")] 
public class GameInput : ScriptableObject
{

    public event EventHandler OnJumpAction;
    public event EventHandler OnDashAction;
    public event EventHandler OnDescendAction;
    public event EventHandler OnMissilePressed;
    public event EventHandler OnMissileReleased;
    public event EventHandler OnSwitchViewAction;
    private PlayerInputActions playerInputActions;
    
    public Vector2 MoveInput { get; private set; }
    public InputActionAsset Actions => playerInputActions.asset; // para trocar as teclas no menu
    public Vector2 LookInput => playerInputActions.Player.Look.ReadValue<Vector2>();
    public bool LookIsFromMouse => playerInputActions.Player.Look.activeControl?.device is Mouse;
    public bool JumpHeld => IsHeld(playerInputActions.Player.Jump);
    public bool DescendHeld => IsHeld(playerInputActions.Player.Descend); // segurar desce em gravidade zero
    public bool FireHeld => IsHeld(playerInputActions.Player.Fire);
    public bool AimHeld => IsHeld(playerInputActions.Player.Aim);
    public bool MissileHeld => IsHeld(playerInputActions.Player.Missile);
    
    
    
    private void OnEnable()
    {
        
        playerInputActions = new PlayerInputActions();
        
        playerInputActions.Player.Enable();

        playerInputActions.Player.Move.started += OnMove;
        playerInputActions.Player.Move.performed += OnMove;
        playerInputActions.Player.Move.canceled += OnMove;

        playerInputActions.Player.Dash.performed += OnDash;
        playerInputActions.Player.Descend.performed += OnDescend;
        
            
        
        playerInputActions.Player.Jump.performed += OnJump;
        playerInputActions.Player.Missile.performed += OnMissileDown;
        playerInputActions.Player.Missile.canceled += OnMissileUp;
        playerInputActions.Player.SwitchView.performed += OnSwitchView;

        
        
    }

    private void OnDisable()
    {
        playerInputActions.Player.Disable();
        
        playerInputActions.Player.Move.started -= OnMove;
        playerInputActions.Player.Move.performed -= OnMove;
        playerInputActions.Player.Move.canceled -= OnMove;
        
        playerInputActions.Player.Dash.performed -= OnDash;
        playerInputActions.Player.Descend.performed -= OnDescend;

        
        playerInputActions.Player.Jump.performed -= OnJump;
        playerInputActions.Player.Missile.performed -= OnMissileDown;
        playerInputActions.Player.Missile.canceled -= OnMissileUp;
        playerInputActions.Player.SwitchView.performed -= OnSwitchView;
    }

    public void OnMove(InputAction.CallbackContext obj)
    {

        MoveInput = playerInputActions.Player.Move.ReadValue<Vector2>();
       

    }
    

    public void OnJump(InputAction.CallbackContext obj)
    {
        
        OnJumpAction?.Invoke(this, EventArgs.Empty);
        
        
    }

    // Desligado nos menus e no pause.
    public void SetGameplayEnabled(bool value)
    {
        if (value) playerInputActions.Player.Enable();
        else playerInputActions.Player.Disable();
    }

    // Lê a tecla de verdade, e não o estado da ação: quem segura o gatilho enquanto escolhe uma carta
    // continua atirando quando os comandos voltam, sem precisar soltar e apertar de novo.
    private static bool IsHeld(InputAction action)
    {
        if (!action.enabled) return false;
        if (action.IsPressed()) return true;
        foreach (InputControl control in action.controls)
            if (control.IsPressed()) return true;
        return false;
    }

    private void OnDescend(InputAction.CallbackContext obj) => OnDescendAction?.Invoke(this, EventArgs.Empty);
    private void OnMissileDown(InputAction.CallbackContext obj) => OnMissilePressed?.Invoke(this, EventArgs.Empty);
    private void OnMissileUp(InputAction.CallbackContext obj) => OnMissileReleased?.Invoke(this, EventArgs.Empty);
    private void OnSwitchView(InputAction.CallbackContext obj) => OnSwitchViewAction?.Invoke(this, EventArgs.Empty);

    public void OnDash(InputAction.CallbackContext obj)
    {
        
        OnDashAction?.Invoke(this, EventArgs.Empty);
        
    }
    
  
}