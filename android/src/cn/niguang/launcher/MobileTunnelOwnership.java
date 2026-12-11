package cn.niguang.launcher;
/** Process-local leases prevent an old Activity's cleanup closing a newer tunnel. */
final class MobileTunnelOwnership {
 private long sequence,current;
 synchronized long claim(){return current=++sequence;}
 synchronized boolean release(long token){if(token<=0||token!=current)return false;current=0;return true;}
 synchronized void invalidate(){current=0;}
}
