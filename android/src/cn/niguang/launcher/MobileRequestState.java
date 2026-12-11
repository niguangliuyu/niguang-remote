package cn.niguang.launcher;
/** Mutation revisions fence off replies that predate a user's latest action. */
final class MobileRequestState {
    private long revision;private boolean busy,uncertain;
    long revision(){return revision;}
    boolean busy(){return busy;}boolean uncertain(){return uncertain;}
    boolean begin(){if(busy||uncertain)return false;revision++;busy=true;return true;}
    void complete(){revision++;busy=false;uncertain=false;}
    void pending(){busy=false;uncertain=true;}
    boolean accepts(long captured){return captured==revision&&!busy&&!uncertain;}
    void invalidate(){revision++;}
}
