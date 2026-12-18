namespace JuDu {
    internal sealed class Preferences {
        public string pickup {get;set;}
        public string toggle {get;set;}
        public string snip {get;set;}
        public string theme {get;set;}
        public int right {get;set;}
        public int top {get;set;}
        public bool located {get;set;}
        public int width {get;set;}
        public int height {get;set;}
        public int badgeRight {get;set;}
        public int badgeTop {get;set;}
        public bool badgePlaced {get;set;}
        public Preferences(){pickup="Ctrl+Alt+J";toggle="Ctrl+Alt+K";snip="Ctrl+Alt+S";theme="system";}
        public Preferences WithKeys(string[] values){
            var result=(Preferences)MemberwiseClone();
            result.SetKeys(values);
            return result;
        }
        public void SetKeys(string[] values){
            pickup=values[0];toggle=values[1];snip=values[2];
        }
    }
}
