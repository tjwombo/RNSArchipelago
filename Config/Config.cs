using System.ComponentModel;

namespace RnSArchipelago.Config;

public class Config : Configurable<Config>
{
    [DisplayName("Starting Configs")]
    public StartUpConfig StartUpConfig { get; set; } = new StartUpConfig();

    [DisplayName("Hint Configs")]
    public HintConfig HintConfig { get; set; } = new HintConfig();

    [DisplayName("Archipelago In Game Messages Configs")]
    public MessageConfig MessageConfig { get; set; } = new MessageConfig();

}