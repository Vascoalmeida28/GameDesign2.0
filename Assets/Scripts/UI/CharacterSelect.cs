using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.UI;

public class CharacterSelect : MonoBehaviour
{
    [SerializeField]public MenuFlow menuFlow;
    [SerializeField]public PlayerMovement chroma, mono;
    [SerializeField]public RectTransform card1, card2;
    [SerializeField]public TMP_Text label1, label2;
    [SerializeField]public Sprite keyboardSprite, gamepadSprite;
    [SerializeField]public float distance = 150f;
    [SerializeField]public Image icon1, icon2;

    private InputDevice device1, device2;
    private bool ready1, ready2;

    void Update()
    {   
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.anyKey.wasPressedThisFrame) Join(kb);

        foreach (Gamepad pad in Gamepad.all)
        {
            bool pressed = pad.buttonEast.wasPressedThisFrame ||
                            pad.buttonNorth.wasPressedThisFrame ||
                            pad.buttonSouth.wasPressedThisFrame ||
                            pad.buttonWest.wasPressedThisFrame ||
                            pad.aButton.wasPressedThisFrame || 
                            pad.xButton.wasPressedThisFrame ||
                            pad.yButton.wasPressedThisFrame ||
                            pad.bButton.wasPressedThisFrame ||
                            pad.crossButton.wasPressedThisFrame ||
                            pad.startButton.wasPressedThisFrame ||
                            pad.circleButton.wasPressedThisFrame ||
                            pad.selectButton.wasPressedThisFrame ||
                            pad.squareButton.wasPressedThisFrame ||
                            pad.triangleButton.wasPressedThisFrame ||
                            pad.leftStickButton.wasPressedThisFrame ||
                            pad.rightStickButton.wasPressedThisFrame;
            
            if (pressed) Join(pad);
        }

        if (device1 != null)
        {
            if (!ready1) Move(device1, card1);
            ready1 = CheckReady(device1, card1, label1, "Player 1", ready1, card2, ready2);
        }

        if (device2 != null)
        {
            if (!ready2) Move(device2, card2);
            ready2 = CheckReady(device2, card2, label2, "Player 2", ready2, card1, ready1);
        }

        if (ready1 && ready2) Finish();
    }

    private void Join(InputDevice device)
    {
        if (device == device1 || device == device2) return;

        if (device1 == null)
        {
            device1 = device;
            label1.text = "Player 1";
            ShowIcon(icon1, device);
        }
        else if (device2 == null)
        {
            device2 = device;
            label2.text = "Player 2";
            ShowIcon(icon2, device);
        }
    }


    private void Move(InputDevice device, RectTransform card)
    {
        Vector2 pos = card.anchoredPosition;

        if (device is Keyboard kb)
        {
            if (kb.aKey.wasPressedThisFrame) pos.x -= distance;
            if (kb.dKey.wasPressedThisFrame) pos.x += distance;
        }

        if (device is Gamepad pad)
        {
            if (pad.leftStick.left.wasPressedThisFrame) pos.x -= distance;
            if (pad.leftStick.right.wasPressedThisFrame) pos.x += distance;
        }

        pos.x = Mathf.Clamp(pos.x, -distance, distance);
        card.anchoredPosition = pos;
    }


    private bool CheckReady(InputDevice device, RectTransform card, TMP_Text label, string playerName, bool ready, RectTransform other, bool otherReady)
    {
        bool pressed = false;
        if (device is Keyboard kb) pressed = kb.spaceKey.wasPressedThisFrame;
        if (device is Gamepad pad) pressed = pad.buttonSouth.wasPressedThisFrame;

        if (!pressed) return ready;

        if (ready)
        {
            label.text = playerName;
            return false;
        }

        float x = card.anchoredPosition.x;
        if (x == 0) return false;
        if (otherReady && x == other.anchoredPosition.x) return false;

        label.text = "Ready!";
        return true;
    }

    private void Finish()
    {
        if (card1.anchoredPosition.x < 0)
        {
            Give(mono, device1);
            Give(chroma, device2);
        }
        else
        {
            Give(chroma, device1);
            Give(mono, device2);
        }

        enabled = false;
        menuFlow.StartGame();
    }

    private void Give(PlayerMovement character, InputDevice device)
    {
        character.useGamepad = device is Gamepad;

        for (int i = 0; i < Gamepad.all.Count; i++)
            if (Gamepad.all[i] == device) character.gamepadIndex = i;
    }

    private void ShowIcon(Image icon, InputDevice device)
    {
        if (device is Keyboard) icon.sprite = keyboardSprite;
        else icon.sprite = gamepadSprite;

        icon.enabled = true;
    }
}