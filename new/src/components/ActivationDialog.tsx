import { useState } from "react";
import { useLicense } from "@/hooks/useLicense";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "./ui/dialog";
import { Button } from "./ui/button";
import { Input } from "./ui/input";
import { Label } from "./ui/label";
import { Key, Loader2, Copy, Check } from "lucide-react";
import { useToast } from "@/hooks/use-toast";

interface ActivationDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSuccess: () => void;
}

export function ActivationDialog({
  open,
  onOpenChange,
  onSuccess,
}: ActivationDialogProps) {
  const { activatePro, getHardwareId, loading } = useLicense();
  const { toast } = useToast();
  const [email, setEmail] = useState("");
  const [licenseKey, setLicenseKey] = useState("");
  const [hardwareId, setHardwareId] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);

  const handleLoadHardwareId = async () => {
    const id = await getHardwareId();
    if (id) {
      setHardwareId(id);
    }
  };

  const handleCopyHardwareId = async () => {
    if (hardwareId) {
      await navigator.clipboard.writeText(hardwareId);
      setCopied(true);
      toast({
        title: "Copied!",
        description: "Hardware ID copied to clipboard",
      });
      setTimeout(() => setCopied(false), 2000);
    }
  };

  const handleActivate = async () => {
    if (!email.trim() || !licenseKey.trim()) {
      toast({
        title: "Invalid Input",
        description: "Please enter both email and license key",
        variant: "destructive",
      });
      return;
    }

    const success = await activatePro(email.trim(), licenseKey.trim());
    if (success) {
      toast({
        title: "Success!",
        description: "License activated successfully",
      });
      onSuccess();
      onOpenChange(false);
    } else {
      toast({
        title: "Activation Failed",
        description: "Invalid license key or email",
        variant: "destructive",
      });
    }
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <Key className="h-5 w-5" />
            Activate License
          </DialogTitle>
          <DialogDescription>
            Enter your license information to activate AutoTrans Pro
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-4">
          {/* Hardware ID */}
          <div className="space-y-2">
            <Label>Hardware ID</Label>
            <div className="flex gap-2">
              {hardwareId ? (
                <>
                  <Input
                    value={hardwareId}
                    readOnly
                    className="font-mono text-xs"
                  />
                  <Button
                    size="icon"
                    variant="outline"
                    onClick={handleCopyHardwareId}
                  >
                    {copied ? (
                      <Check className="h-4 w-4 text-green-500" />
                    ) : (
                      <Copy className="h-4 w-4" />
                    )}
                  </Button>
                </>
              ) : (
                <Button
                  variant="outline"
                  onClick={handleLoadHardwareId}
                  className="w-full"
                >
                  Show Hardware ID
                </Button>
              )}
            </div>
            <p className="text-xs text-muted-foreground">
              Share this ID when purchasing a license
            </p>
          </div>

          {/* Email */}
          <div className="space-y-2">
            <Label htmlFor="email">Email</Label>
            <Input
              id="email"
              type="email"
              placeholder="your@email.com"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              disabled={loading}
            />
          </div>

          {/* License Key */}
          <div className="space-y-2">
            <Label htmlFor="key">License Key</Label>
            <Input
              id="key"
              type="text"
              placeholder="XXXXX-XXXXX-XXXXX-XXXXX"
              value={licenseKey}
              onChange={(e) => setLicenseKey(e.target.value)}
              disabled={loading}
              className="font-mono"
            />
          </div>

          {/* Instructions */}
          <div className="rounded-lg border border-blue-200 bg-blue-50 dark:border-blue-900 dark:bg-blue-950 p-3">
            <p className="text-xs text-blue-900 dark:text-blue-100">
              <strong>How to get a license:</strong>
              <br />
              1. Copy your Hardware ID
              <br />
              2. Contact support or visit our website
              <br />
              3. Receive your license key via email
              <br />
              4. Enter your email and key here
            </p>
          </div>
        </div>

        <DialogFooter className="flex-col sm:flex-row gap-2">
          <Button
            variant="outline"
            onClick={() => onOpenChange(false)}
            disabled={loading}
            className="w-full sm:w-auto"
          >
            Cancel
          </Button>
          <Button
            onClick={handleActivate}
            disabled={loading || !email || !licenseKey}
            className="w-full sm:w-auto"
          >
            {loading ? (
              <>
                <Loader2 className="mr-2 h-4 w-4 animate-spin" />
                Activating...
              </>
            ) : (
              "Activate"
            )}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
