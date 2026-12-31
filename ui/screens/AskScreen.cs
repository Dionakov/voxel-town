using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Asks the player a yes or no question. The question only appears once no other screen is open. Closing
/// the screen counts as no answer.
/// </summary>
public partial class AskScreen : PanelScreen
{
    private const float MinimumWidth = 600.0f;

    private readonly record struct Question(string Title, string Text, string Yes, Action OnYes, string No, Action? OnNo, Control? Details);

    private readonly Queue<Question> _waiting = new();
    private readonly Label _text = Widgets.Paragraph("");
    private readonly VBoxContainer _details = new();
    private readonly HBoxContainer _buttons = new() { Alignment = BoxContainer.AlignmentMode.End };

    public AskScreen() : base(new Vector2(MinimumWidth, 0.0f), hasCloseButton: false) => Content.Row(_text, _details, _buttons);

    /// <param name="yes">The text of the button that accepts, such as "Let them in".</param>
    /// <param name="details">Shown below the text, such as a list of people.</param>
    /// <param name="no">The text of a button that refuses, if refusing isn't the same as answering later. Empty for no such button.</param>
    public void Ask(string title, string text, string yes, Action onYes, string no = "", Action? onNo = null, Control? details = null) =>
        _waiting.Enqueue(new Question(title, text, yes, onYes, no, onNo, details));

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (_waiting.Count > 0 && !GetParent<Screens>().IsAnyOpen)
        {
            ShowQuestion(_waiting.Dequeue());
        }
    }

    private void ShowQuestion(Question question)
    {
        Title = question.Title;
        _text.Text = question.Text;
        _details.Clear();
        if (question.Details != null)
        {
            _details.AddChild(question.Details);
        }
        _buttons.Clear();
        _buttons.Row(Widgets.Button("Not now", Close));
        if (question.No != "")
        {
            _buttons.AddChild(Widgets.Button(question.No, () => Answer(question.OnNo)));
        }
        _buttons.AddChild(Widgets.MainButton(question.Yes, () => Answer(question.OnYes)));
        Open();
    }

    private void Answer(Action? onChosen)
    {
        Close();
        onChosen?.Invoke();
    }
}
