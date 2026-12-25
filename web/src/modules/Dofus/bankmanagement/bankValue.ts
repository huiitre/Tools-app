import type { ItemPrice } from '@/modules/Dofus/item/types/item.types';
import type { BankItem } from './domain/BankItem';

export interface BankValue {
  totalValue: number;
  withPrice: number;
  withoutPrice: number;
}

//* Valeur de la banque aux prix moyens ; un objet sans prix connu compte 0.
export function bankValue(items: BankItem[], getPrice: (itemId: number) => ItemPrice | undefined): BankValue {
  let totalValue = 0;
  let withPrice = 0;
  let withoutPrice = 0;

  for (const item of items) {
    const price = item.metadata ? getPrice(item.metadata.id)?.communityAveragePrice ?? 0 : 0;
    if (price > 0) {
      totalValue += price * item.quantity;
      withPrice++;
    } else {
      withoutPrice++;
    }
  }

  return { totalValue, withPrice, withoutPrice };
}
