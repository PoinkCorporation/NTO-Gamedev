using System.Collections.Generic;

public sealed class DialogueTags
{
    public string Face { get; private set; }
    public string Speaker { get; private set; }
    public string Audio { get; private set; }

    const string SPEAKER_TAG = "speaker";
    const string FACE_TAG = "face";
    const string AUDIO_TAG = "audio";


    public DialogueTags(string face = null, string speaker = null, string audio = null) {
        Face = face;
        Speaker = speaker;
        Audio = audio;
    }

    static public DialogueTags Parse(List<string> inkTags)
    {
        string face = null, speaker = null, audio = null;
        foreach (string rawTag in inkTags)
        {
            string[] split = rawTag.Split(':', 2);
            if (split.Length != 2) continue;

            string value = split[1].Trim();
            switch (split[0].Trim())
            {
                case SPEAKER_TAG: 
                    speaker = value; 
                    break;
                
                case FACE_TAG: 
                    face = value; 
                    break;
                
                case AUDIO_TAG: 
                    audio = value; 
                    break;
                
                default:
                    break;
            }
        }
        return new DialogueTags(face, speaker, audio);
    }
}
