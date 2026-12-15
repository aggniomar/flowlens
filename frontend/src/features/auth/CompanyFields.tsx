import { useFormContext } from 'react-hook-form'
import { FormField } from '@/components/form/FormField'
import { Input } from '@/components/ui/input'
import { NativeSelect } from '@/components/ui/select'
import { COMPANY_SIZES, type ProfileForm } from './schemas'

type CompanyKey = keyof ProfileForm['company']

/** "Votre entreprise" fields shared by the registration and profile forms. */
export function CompanyFields() {
  const {
    register,
    formState: { errors },
  } = useFormContext<ProfileForm>()

  const field = (name: CompanyKey, label: string, optional = false, autoComplete?: string) => {
    const id = `company-${name}`
    const error = errors.company?.[name]?.message
    return (
      <FormField id={id} label={label} error={error} optional={optional}>
        <Input
          id={id}
          autoComplete={autoComplete}
          aria-invalid={error ? true : undefined}
          {...register(`company.${name}`)}
        />
      </FormField>
    )
  }

  const sizeError = errors.company?.size?.message

  return (
    <>
      {field('name', 'Raison sociale', false, 'organization')}
      {field('industry', 'Secteur')}
      <FormField id="company-size" label="Taille (salariés)" error={sizeError}>
        <NativeSelect
          id="company-size"
          aria-invalid={sizeError ? true : undefined}
          {...register('company.size')}
        >
          <option value="">Choisir…</option>
          {COMPANY_SIZES.map((size) => (
            <option key={size} value={size}>
              {size}
            </option>
          ))}
        </NativeSelect>
      </FormField>
      {field('country', 'Pays', false, 'country-name')}
      {field('city', 'Ville', false, 'address-level2')}
      {field('address', 'Adresse', false, 'street-address')}
      {field('website', 'Site web', true, 'url')}
      {field('legalId', 'Identifiant légal (ICE, RC…)', true)}
    </>
  )
}
