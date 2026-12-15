import { z } from 'zod'

/** Same limits as the backend (Project.NameMaxLength / DescriptionMaxLength). */
export const PROJECT_NAME_MAX = 100
export const PROJECT_DESCRIPTION_MAX = 500

export const projectSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, 'Le nom du projet est obligatoire.')
    .max(PROJECT_NAME_MAX, `Le nom du projet ne doit pas dépasser ${PROJECT_NAME_MAX} caractères.`),
  description: z
    .string()
    .trim()
    .max(
      PROJECT_DESCRIPTION_MAX,
      `La description ne doit pas dépasser ${PROJECT_DESCRIPTION_MAX} caractères.`,
    ),
})

export type ProjectForm = z.infer<typeof projectSchema>
