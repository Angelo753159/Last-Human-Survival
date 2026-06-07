// fix per multi-touch: senza questo i bottoni non funzionano
// mentre il joystick sinistro è premuto (touch index 0 bloccato)
using Godot;

public partial class TouchButton : Button
{
    public override void _GuiInput(InputEvent @event)
    {
        base._GuiInput(@event);
        if (@event is InputEventScreenTouch touch && touch.Index != 0)
        {
            AcceptEvent();
            if (touch.Pressed)
            {
                EmitSignal(SignalName.ButtonDown);
                Modulate = new Color(1.5f, 1.5f, 1.5f);
            }
            else
            {
                EmitSignal(SignalName.ButtonUp);
                EmitSignal(SignalName.Pressed);
                Modulate = Colors.White;
            }
        }
    }
}
