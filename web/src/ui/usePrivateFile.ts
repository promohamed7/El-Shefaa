// Prescriptions and consultation attachments need the bearer token, so a plain link cannot open them. The file is
// fetched and shown from an object URL in a new tab. The tab is opened during the click itself: browsers block
// window.open once the click is over, and the download can take longer than that.
import { useMutation } from "@tanstack/react-query";
import { apiBlobUrl } from "@/api/client";
import { useErrorToast } from "@/ui/feedback";

const REVOKE_AFTER_MS = 60_000;

export function usePrivateFile() {
  const errorToast = useErrorToast();
  const load = useMutation({
    mutationFn: async ({ path, tab }: { path: string; tab: Window | null }) => {
      try {
        const url = await apiBlobUrl(path);
        if (tab) tab.location.href = url;
        else window.open(url, "_blank", "noopener");
        setTimeout(() => URL.revokeObjectURL(url), REVOKE_AFTER_MS);
      } catch (error) {
        tab?.close();
        throw error;
      }
    },
    onError: errorToast,
  });
  return {
    open: (path: string) => {
      const tab = window.open("", "_blank");
      if (tab) tab.opener = null;
      load.mutate({ path, tab });
    },
    /** The path being fetched, so only that button shows as busy. */
    busyPath: load.isPending ? load.variables?.path : undefined,
  };
}
