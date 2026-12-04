using System;
using System.Collections.Generic;

public class Question {
    public string Text; public string[] Answers; public int Right;
    public Question(string t, int right, params string[] a) { Text = t; Right = right; Answers = a; }
}

// The Pointer Operator's Manual, 1995 edition. Questions are drawn five at a time.
public static class Questions {
    public static readonly Question[] Pool = {
        new Question("A window is flashing in the taskbar. You should:", 0, "Yield.", "Click it.", "Pretend you did not see it."),
        new Question("Two windows overlap at an intersection. Who has the right of way?", 1, "The larger window.", "The window on top.", "Whichever one Doris prefers."),
        new Question("The pointer turns into an hourglass. This means:", 2, "You may proceed.", "The pointer is tired.", "Stop and wait. Do not honk."),
        new Question("What is the speed limit on the desktop?", 0, "There is none. Please be reasonable.", "55 pixels per hour.", "Whatever the mouse pad allows."),
        new Question("When parking the pointer for more than two minutes, you must:", 1, "Leave the engine running.", "Have a current registration.", "Park it on the Recycle Bin."),
        new Question("A double-click at a four-way stop means:", 2, "You arrived first.", "You are in a hurry.", "Nothing. Double-clicking at a stop sign is not recognized."),
        new Question("The pointer has changed into a hand. You are now:", 0, "Over a link. Proceed with caution.", "Under arrest.", "Waving at someone."),
        new Question("You see a scroll bar ahead. You should:", 1, "Accelerate.", "Expect the road to continue.", "Turn back. The page ends here."),
        new Question("Dragging a file is permitted:", 0, "With the button held the entire time.", "On Sundays.", "Only by licensed movers."),
        new Question("Which of these is a no-parking zone?", 2, "The Start button.", "The middle of a document.", "Anywhere, if your registration has lapsed."),
        new Question("A text cursor is blinking. This means:", 1, "Hazard lights. Pull over.", "Someone is expected to type.", "It is cold."),
        new Question("Right-clicking is used to:", 0, "Ask for more options.", "Turn right.", "Signal a lane change."),
        new Question("The pointer reaches the edge of the screen. It should:", 2, "Keep going.", "Report to the next monitor without a visa.", "Stop. The edge is final, unless there is another monitor."),
        new Question("Is it legal to hover over a button without clicking?", 0, "Yes, for up to two minutes.", "No. Commit to something.", "Only with a hover permit."),
        new Question("Your pointer is towed between monitors. The miles count as:", 1, "Double.", "Nothing. Towing is not mileage.", "Frequent flyer miles."),
        new Question("When a dialog box asks Are You Sure, the correct answer is:", 2, "Yes.", "No.", "Read the question first."),
        new Question("How many pointers may be operated at once by one person?", 0, "One.", "Two, if ambidextrous.", "As many as the budget allows."),
        new Question("A spinning circle appears next to the pointer. You should:", 1, "Spin with it.", "Wait patiently, like the rest of us.", "Restart the PC immediately."),
        new Question("The pointer has a small question mark beside it. It is:", 2, "Lost.", "Unsure of itself.", "In Help mode. Click what you want explained."),
        new Question("Your pointer leaves a trail of copies behind it. This is:", 0, "A setting. Not a crime.", "Littering.", "A ghost."),
        new Question("What should you do after a collision with a window edge?", 1, "Leave the scene.", "Exchange information with the window.", "Blame the mouse pad."),
        new Question("Which pointer requires a commercial license?", 2, "The arrow.", "The I-beam.", "Any pointer used to move a whole folder of files."),
        new Question("A crosshair pointer means you are about to:", 0, "Select something precisely.", "Be hunted.", "Draw a map."),
        new Question("Shaking the mouse to find the pointer is:", 1, "A moving violation.", "Permitted. Everyone loses it sometimes.", "A form of dancing."),
        new Question("The minimum following distance behind another pointer is:", 2, "Two car lengths.", "Three pixels.", "Not applicable. There is only one pointer."),
        new Question("When may you click on an ad?", 0, "Only when you mean to.", "Whenever it asks.", "Every time it moves."),
        new Question("The pointer is not moving, but the mouse is. You should check:", 1, "The weather.", "That the mouse is plugged in.", "Your insurance."),
        new Question("Highlighting text is done by:", 2, "Painting it yellow.", "Clicking each letter.", "Dragging across it with the button held."),
        new Question("A resize arrow with two heads means:", 0, "The window edge can be moved.", "Two-way traffic.", "The pointer is confused."),
        new Question("Your pointer is booted. The fastest way to remove the boot is:", 1, "Shaking it off.", "Paying the fine at the DMV.", "Restarting Windows."),
        new Question("It is 4:58 PM. The DMV closes at 5:00. You should:", 2, "Run.", "Come back tomorrow.", "Take a number. Doris will see you eventually."),
        new Question("Which is NOT a valid use of a pointer?", 0, "Lifting heavy objects.", "Pointing.", "Clicking."),
        new Question("Hovering over a menu opens it. Leaving the menu:", 1, "Is illegal.", "Closes it, usually.", "Requires a form."),
        new Question("A pointer may carry how many files at once when dragging?", 2, "One.", "Five, with a trailer.", "As many as you selected."),
        new Question("A middle click is:", 0, "Legal, but most people forget it exists.", "Reserved for the government.", "A click in the middle of the screen."),
        new Question("The pointer is inside a game and has disappeared. It is:", 1, "Stolen.", "Off duty while the game is playing.", "Hiding from Doris."),
        new Question("Moving the pointer in small circles while thinking is:", 2, "Loitering.", "Prohibited after dark.", "Allowed, and it counts toward your miles."),
        new Question("What does a red X in the top corner of a window mean?", 0, "Close this window.", "Danger. Do not enter.", "Pirate treasure."),
        new Question("When a pointer reaches 500 miles it must:", 1, "Be retired.", "Be inspected at the DMV.", "Receive a cake."),
        new Question("Which of these must be renewed every 500 miles?", 2, "Your mouse pad.", "Your monitor.", "Your pointer's registration."),
    };

    public static readonly string[] Rejections = {
        "Odometer reading must be written in miles, not feelings.",
        "Signature leaves the box. The box is there for a reason.",
        "You initialed in the wrong shade of black.",
        "Primary use cannot be the same as last time. It is suspicious.",
        "This form is Form 500-P. You have filled in Form 500-P. We needed the other Form 500-P.",
        "Collisions must be reported in the order they occurred.",
        "Signature does not match the one on file. The one on file is a smudge.",
        "Doris cannot read your handwriting. Doris cannot read anyone's handwriting.",
        "Form submitted with too much confidence.",
        "The pointer in your signature is pointing the wrong way.",
        "Section 2 was answered in pencil. All pointers are pen.",
        "Please wait for the clerk to say next before approaching the window.",
    };

    public static List<Question> Draw(Random r, int n) {
        List<int> idx = new List<int>(); for (int i = 0; i < Pool.Length; i++) idx.Add(i);
        List<Question> q = new List<Question>();
        for (int i = 0; i < n && idx.Count > 0; i++) { int k = r.Next(idx.Count); q.Add(Pool[idx[k]]); idx.RemoveAt(k); }
        return q;
    }
}
