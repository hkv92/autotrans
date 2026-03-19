import { useEffect, useState } from "react";
import { useLicense } from "@/hooks/useLicense";
import { ProInfo } from "@/types/license";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "./ui/dialog";
import { Button } from "./ui/button";
import { Badge } from "./ui/badge";
import { CheckCircle2, Mail, Key, Calendar } from "lucide-react";

interface ProInfoDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

export function ProInfoDialog({ open, onOpenChange }: ProInfoDialogProps) {
  const { getProInfo } = useLicense();
  const [proInfo, setProInfo] = useState<ProInfo | null>(null);

  useEffect(() => {
    if (open) {
      loadProInfo();
    }
  }, [open]);

  const loadProInfo = async () => {
    const info = await getProInfo();
    if (info) {
      setProInfo(info);
    }
  };

  if (!proInfo) {
    return null;
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <CheckCircle2 className="h-5 w-5 text-green-500" />
            AutoTrans Pro
          </DialogTitle>
          <DialogDescription>
            Your license is active and verified
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-4">
          {/* Status Badge */}
          <div className="flex justify-center">
            <Badge className="bg-green-500 hover:bg-green-600 text-white px-4 py-2 text-sm">
              ✓ Pro License Active
            </Badge>
          </div>

          {/* License Details */}
          <div className="space-y-3">
            <div className="rounded-lg border p-3 space-y-2">
              <div className="flex items-start gap-2">
                <Mail className="h-4 w-4 text-muted-foreground mt-0.5" />
                <div className="flex-1 space-y-1">
                  <p className="text-xs font-medium text-muted-foreground">
                    Email
                  </p>
                  <p className="text-sm font-mono">{proInfo.email}</p>
                </div>
              </div>
            </div>

            <div className="rounded-lg border p-3 space-y-2">
              <div className="flex items-start gap-2">
                <Key className="h-4 w-4 text-muted-foreground mt-0.5" />
                <div className="flex-1 space-y-1">
                  <p className="text-xs font-medium text-muted-foreground">
                    License Key
                  </p>
                  <p className="text-sm font-mono break-all">{proInfo.key}</p>
                </div>
              </div>
            </div>

            <div className="rounded-lg border p-3 space-y-2">
              <div className="flex items-start gap-2">
                <Calendar className="h-4 w-4 text-muted-foreground mt-0.5" />
                <div className="flex-1 space-y-1">
                  <p className="text-xs font-medium text-muted-foreground">
                    Activated At
                  </p>
                  <p className="text-sm">
                    {new Date(proInfo.activated_at).toLocaleString()}
                  </p>
                </div>
              </div>
            </div>
          </div>

          {/* Features */}
          <div className="rounded-lg border border-green-200 bg-green-50 dark:border-green-900 dark:bg-green-950 p-3">
            <p className="text-xs font-medium text-green-900 dark:text-green-100 mb-2">
              Pro Features:
            </p>
            <ul className="text-xs text-green-800 dark:text-green-200 space-y-1">
              <li>✓ Unlimited translations</li>
              <li>✓ No trial time limit</li>
              <li>✓ Priority support</li>
              <li>✓ All future updates</li>
            </ul>
          </div>
        </div>

        <DialogFooter>
          <Button onClick={() => onOpenChange(false)} className="w-full">
            Close
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
