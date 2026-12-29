namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class WebhookCustomField {
    public WebhookCustomField(string alias, string text) {
        Alias = alias;
        Text = text;
    }

    public string Alias { get; }
    public string Text { get; }
}
