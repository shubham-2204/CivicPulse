import { Injectable, inject } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import type { ApiProblem } from '../contracts/problem';

@Injectable({ providedIn: 'root' })
export class ErrorMapper {
  private readonly transloco = inject(TranslocoService);

  messageFor(problem: ApiProblem): string {
    const code = problem.code;
    if (code) {
      const key = `errors.${code}`;
      const translated = this.transloco.translate(key);
      if (translated && translated !== key) {
        return translated;
      }
    }
    return problem.detail ?? problem.title ?? 'Please try again in a moment.';
  }

  fieldMessage(code: string): string {
    const key = `errors.${code}`;
    const translated = this.transloco.translate(key);
    return translated && translated !== key ? translated : code;
  }

  fieldMessageFrom(
    errors: Record<string, string[]> | null | undefined,
    field: string,
  ): string | null {
    const raw = errors?.[field]?.[0];
    return raw ? this.fieldMessage(raw) : null;
  }
}
