import { create } from 'zustand';
import { TranslationResult } from '@/types/translation';

interface TranslationStore {
  currentResult: TranslationResult | null;
  setResult: (result: TranslationResult | null) => void;
}

export const useTranslationStore = create<TranslationStore>((set) => ({
  currentResult: null,
  setResult: (result) => set({ currentResult: result }),
}));
