# Templates

A template is a window built once with `%TOKENS%` in its text, then filled in per player without building it again. It suits windows that look the same for everyone apart from a few values, such as a kill card, a profile or a sorted list.

```csharp
private EzTemplate _card;

private void OnServerInitialized()
{
    ImageContainer card = ImageContainer.Create("card", Layer.Overlay, Anchor.Center, new Offset(-120f, -40f, 120f, 40f))
        .WithStyle(EzStyle.Background);
    TextContainer.Create(card, Anchor.FullStretch, new Offset(10f, 0f, -10f, 0f))
        .WithText("%NAME%  •  %KILLS% kills");
    _card = EzTemplate.From(card);
}

private void ShowCard(BasePlayer player, int kills)
    => EzUI.Send(player, _card.Fill("NAME", player.displayName, "KILLS", kills.ToString()));
```

- **Tokens:** letters, digits and `_` between two `%` signs. A lone `%`, such as "50% off", stays as it is.
- **Values:** they're escaped as they go in, so any text is safe, including quotes and player names.
- **Missing tokens:** a token with no value stays as written, so it's easy to spot.
- **Filling:** `Fill` takes name and value pairs, or a dictionary.
- **Listing tokens:** `_card.Tokens` lists the tokens in the template.
- **Callbacks:** buttons in a template need plain commands (`WithCommand`). Callbacks belong to windows shown with `EzUI.Show`.
