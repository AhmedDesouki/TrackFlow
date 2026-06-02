export function computeBurnPercent(
  budget: { type: 'time' | 'money'; amount: number },
  loggedHours: number,
  loggedAmount: number
): number {
  if (budget.amount <= 0) return 0;
  const consumed = budget.type === 'time' ? loggedHours : loggedAmount;
  return (consumed / budget.amount) * 100;
}

export function burnBarColorClass(burnPercent: number): 'normal' | 'warning' | 'danger' {
  if (burnPercent >= 100) return 'danger';
  if (burnPercent >= 80) return 'warning';
  return 'normal';
}

export function isOverBudget(burnPercent: number): boolean {
  return burnPercent >= 100;
}
