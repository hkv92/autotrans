import { useEffect, useState } from "react";
import { useLicense } from "@/hooks/useLicense";
import { TrialInfo } from "@/types/license";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "./ui/dialog";
import { Button } from "./ui/button";
import { Clock, AlertCircle } from "lucide-react";

interface TrialStatusDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onActivate: () => void;
}

export function TrialStatusDialog({
  open,
  onOpenChange,
  onActivate,
}: TrialStatusDialogProps) {
  const { getTrialInfo } = useLicense();
  const [trialInfo, setTrialInfo] = useState<TrialInfo | null>(null);
  const [timeLeft, setTimeLeft] = useState<string>("");

  useEffect(() => {
    if (open) {
      loadTrialInfo();
    }
  }, [open]);

  const loadTrialInfo = async () => {
    const info = await getTrialInfo();
    if (info) {
      setTrialInfo(info);
      updateTimeLeft(info.remaining_seconds);
    }
  };

  const updateTimeLeft = (seconds: number) => {
    if (seconds <= 0) {
      setTimeLeft("Trial expired");
      return;
    }

    const days = Math.floor(seconds / 86400);
    const hours = Math.floor((seconds % 86400) / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    const secs = seconds % 60;

    if (days > 0) {
      setTimeLeft(`${days}d ${hours}h ${minutes}m`);
    } else if (hours > 0) {
      setTimeLeft(`${hours}h ${minutes}m ${secs}s`);
    } else if (minutes > 0) {
      setTimeLeft(`${minutes}m ${secs}s`);
    } else {
      setTimeLeft(`${secs}s`);
    }
  };

  // Update countdown every second
  useEffect(() => {
    if (!trialInfo || trialInfo.remaining_seconds <= 0) return;

    const interval = setInterval(() => {
      if (trialInfo) {
        const newRemaining = trialInfo.remaining_seconds - 1;
        if (newRemaining >= 0) {
          updateTimeLeft(newRemaining);
          setTrialInfo({ ...trialInfo, remaining_seconds: newRemaining });
        } else {
          clearInterval(interval);
          setTimeLeft("Trial expired");
        }
      }
    }, 1000);

    return () => clearInterval(interval);
  }, [trialInfo]);

  if (!trialInfo) {
    return null;
  }

  const isExpired = trialInfo.remaining_seconds <= 0;
  const isExpiringSoon = trialInfo.remaining_seconds < 300; // < 5 minutes

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            {isExpired ? (
              <>
                <AlertCircle className="h-5 w-5 text-destructive" />
                Trial Expired
              </>
            ) : (
              <>
                <Clock className="h-5 w-5 text-primary" />
                Trial Active
              </>
            )}
          </DialogTitle>
          <DialogDescription>
            {isExpired
              ? "Your trial period has ended. Activate a license to continue using AutoTrans."
              : "You are using AutoTrans in trial mode."}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-4">
          {/* Time Remaining */}
          <div className="rounded-lg border p-4 space-y-2">
            <div className="flex items-center justify-between">
              <span className="text-sm font-medium">Time Remaining:</span>
              <span
                className={`text-lg font-bold ${
                  isExpired
                    ? "text-destructive"
                    : isExpiringSoon
                    ? "text-orange-500"
                    : "text-primary"
                }`}
              >
                {timeLeft}
              </span>
            </div>
            <div className="text-xs text-muted-foreground">
              Trial started:{" "}
              {new Date(trialInfo.start_time).toLocaleString()}
            </div>
            <div className="text-xs text-muted-foreground">
              Trial ends: {new Date(trialInfo.end_time).toLocaleString()}
            </div>
          </div>

          {/* License State */}
          <div className="rounded-lg border p-4">
            <div className="flex items-center justify-between">
              <span className="text-sm font-medium">License Status:</span>
              <span
                className={`text-sm font-semibold px-2 py-1 rounded ${
                  trialInfo.state === "Trial"
                    ? "bg-blue-100 text-blue-700 dark:bg-blue-900 dark:text-blue-300"
                    : trialInfo.state === "Pending"
                    ? "bg-orange-100 text-orange-700 dark:bg-orange-900 dark:text-orange-300"
                    : "bg-green-100 text-green-700 dark:bg-green-900 dark:text-green-300"
                }`}
              >
                {trialInfo.state}
              </span>
            </div>
          </div>
        </div>

        <DialogFooter className="flex-col sm:flex-row gap-2">
          <Button
            variant="outline"
            onClick={() => onOpenChange(false)}
            className="w-full sm:w-auto"
          >
            Close
          </Button>
          <Button onClick={onActivate} className="w-full sm:w-auto">
            Activate License
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
