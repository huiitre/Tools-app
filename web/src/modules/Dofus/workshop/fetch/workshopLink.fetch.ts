import { clientCoreDofus } from '@/services/axiosInstance';
import { WorkshopLinkSource } from '@/modules/Dofus/workshop/types/workshop.types';

export const useAddWorkshopLink = async (
  workshopId: number,
  data: { url: string; source: WorkshopLinkSource },
) => {
  return await clientCoreDofus.post(`/dofus/workshops/${workshopId}/links`, data);
};

export const useUpdateWorkshopLink = async (
  workshopId: number,
  linkId: number,
  data: { url: string; label: string },
) => {
  return await clientCoreDofus.put(`/dofus/workshops/${workshopId}/links/${linkId}`, data);
};

export const useDeleteWorkshopLink = async (workshopId: number, linkId: number) => {
  return await clientCoreDofus.delete(`/dofus/workshops/${workshopId}/links/${linkId}`);
};
