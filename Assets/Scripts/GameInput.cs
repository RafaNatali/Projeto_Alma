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
    private PlayerInputActions playerInputActions;
    
    public Vector2 MoveInput { get; private set; }
    public Vector2 LookInput => playerInputActions.Player.Look.ReadValue<Vector2>();
    public bool LookIsFromMouse => playerInputActions.Player.Look.activeControl?.device is Mouse;
    
    
    
    private void OnEnable()
    {
        
        playerInputActions = new PlayerInputActions();
        
        playerInputActions.Player.Enable();

        playerInputActions.Player.Move.started += OnMove;
        playerInputActions.Player.Move.performed += OnMove;
        playerInputActions.Player.Move.canceled += OnMove;

        playerInputActions.Player.Dash.performed += OnDash;
        
            
        
        playerInputActions.Player.Jump.performed += OnJump;

        
        
    }

    private void OnDisable()
    {
        playerInputActions.Player.Disable();
        
        playerInputActions.Player.Move.started -= OnMove;
        playerInputActions.Player.Move.performed -= OnMove;
        playerInputActions.Player.Move.canceled -= OnMove;
        
        playerInputActions.Player.Dash.performed -= OnDash;

        
        playerInputActions.Player.Jump.performed -= OnJump;
    }

    public void OnMove(InputAction.CallbackContext obj)
    {

        MoveInput = playerInputActions.Player.Move.ReadValue<Vector2>();
       

    }
    

    public void OnJump(InputAction.CallbackContext obj)
    {
        
        OnJumpAction?.Invoke(this, EventArgs.Empty);
        
        
    }

    public void OnDash(InputAction.CallbackContext obj)
    {
        
        OnDashAction?.Invoke(this, EventArgs.Empty);
        
    }
    
  
}