import { request } from './http'

export const teamApi = {
  list: () => request<string[]>('/team'),
}
