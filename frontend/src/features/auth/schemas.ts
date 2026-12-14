import { z } from 'zod'
import type { CompanyDto } from '@/api/types'

/** Same rules as the backend validators (backend/src/FlowLens.Application/Validation). */

export const COMPANY_SIZES = ['1-10', '11-50', '51-200', '201-1000', '1000+'] as const

const required = (label: string, max = 100) =>
  z
    .string()
    .trim()
    .min(1, `${label} est obligatoire.`)
    .max(max, `${label} ne doit pas dépasser ${max} caractères.`)

export const passwordSchema = z
  .string()
  .min(8, 'Le mot de passe doit contenir au moins 8 caractères.')
  .regex(/[A-Z]/, 'Le mot de passe doit contenir une majuscule.')
  .regex(/[a-z]/, 'Le mot de passe doit contenir une minuscule.')
  .regex(/[0-9]/, 'Le mot de passe doit contenir un chiffre.')
  .regex(/[^a-zA-Z0-9]/, 'Le mot de passe doit contenir un caractère spécial.')

export const emailSchema = z
  .string()
  .trim()
  .min(1, "L'e-mail est obligatoire.")
  .pipe(z.email("L'e-mail n'est pas valide."))

const phoneSchema = z
  .string()
  .trim()
  .min(1, 'Le téléphone est obligatoire.')
  .regex(/^\+?[0-9 .\-()]{8,20}$/, "Le numéro de téléphone n'est pas valide.")

export const companySchema = z.object({
  name: required('La raison sociale', 200),
  industry: required('Le secteur'),
  size: z.enum(COMPANY_SIZES, 'Choisissez la taille de l’entreprise.'),
  country: required('Le pays'),
  city: required('La ville'),
  address: required("L'adresse", 300),
  website: z
    .string()
    .trim()
    .max(300)
    .refine(
      (v) => v === '' || /^https?:\/\/\S+$/i.test(v),
      'Le site web doit commencer par http(s)://.',
    ),
  legalId: z.string().trim().max(50),
})

export const personalSchema = z.object({
  firstName: required('Le prénom'),
  lastName: required('Le nom'),
  phone: phoneSchema,
  jobTitle: required('Le poste'),
})

export const registerSchema = personalSchema
  .extend({
    email: emailSchema,
    password: passwordSchema,
    confirmPassword: z.string(),
    company: companySchema,
  })
  .refine((data) => data.password === data.confirmPassword, {
    path: ['confirmPassword'],
    message: 'Les mots de passe ne correspondent pas.',
  })

export const profileSchema = personalSchema.extend({ company: companySchema })

export const loginSchema = z.object({
  email: emailSchema,
  password: z.string().min(1, 'Le mot de passe est obligatoire.'),
})

export const resetPasswordSchema = z
  .object({ newPassword: passwordSchema, confirmPassword: z.string() })
  .refine((data) => data.newPassword === data.confirmPassword, {
    path: ['confirmPassword'],
    message: 'Les mots de passe ne correspondent pas.',
  })

export type RegisterForm = z.input<typeof registerSchema>
export type ProfileForm = z.input<typeof profileSchema>
export type CompanyForm = z.input<typeof companySchema>
export type LoginForm = z.input<typeof loginSchema>
export type ResetPasswordForm = z.input<typeof resetPasswordSchema>

export const emptyCompany: CompanyForm = {
  name: '',
  industry: '',
  size: '' as CompanyForm['size'],
  country: 'Maroc',
  city: '',
  address: '',
  website: '',
  legalId: '',
}

/** Converts the form values to the API DTO (empty optional fields become null). */
export function toCompanyDto(company: CompanyForm): CompanyDto {
  return {
    ...company,
    website: company.website.trim() === '' ? null : company.website.trim(),
    legalId: company.legalId.trim() === '' ? null : company.legalId.trim(),
  }
}

export function fromCompanyDto(company: CompanyDto): CompanyForm {
  return {
    ...company,
    size: company.size as CompanyForm['size'],
    website: company.website ?? '',
    legalId: company.legalId ?? '',
  }
}
