/** Nested address on `UserResource` (user editor and CRUD JSON). */
export interface Address {
    /** Assigned by the database on create; optional in POST bodies. */
    id?: string;
    city?: string;
    country?: string;
    postalCode?: string;
    state?: string;
    streetName?: string;
    streetNumber?: string;
}

/**
 * Session storage and loosely typed HTTP responses for users and auth.
 *
 * The API returns `{ userName, token }` on login and `UserResource` fields on CRUD.
 * This class mixes legacy tutorial names (`username`, `firstName`) with API names
 * (`loginName`, `userName`, nested `address`). Add/edit and list responses populate the
 * API-aligned fields; register still maps legacy form fields on submit.
 *
 * @see docs/front-end-models.md
 */
export class User {
    /** Primary key from `GET/PUT/DELETE /api/v1/users/{id}` (string in Angular, int in API). */
    id: string;
    /** Legacy login form control name; maps to API `userName` in login requests. */
    username: string;
    /** JWT login response and session field — matches API `Credentials.userName`. */
    userName: string;
    /** API-aligned unique login identifier (`UserResource.loginName`). */
    loginName: string;
    /** API-aligned display name (`UserResource.displayName`). */
    displayName: string;
    /** ISO date string from the user editor (`UserResource.dateOfBirth`). */
    dateOfBirth: string;
    /** Country code or name (`UserResource.country`). */
    country: string;
    /** Register form only — not persisted by the API. */
    password: string;
    /** Legacy register form field; mapped to `displayName` on submit. */
    firstName: string;
    /** Legacy register form field; appended to `displayName` on submit. */
    lastName: string;
    /** JWT bearer token returned by `POST /api/v1/auth/login`. */
    token: string;
    /** Active flag (`UserResource.isActive`); set on register submit and user editor. */
    isActive?: boolean;
    /** Numeric salary (`UserResource.salary`); user editor only. */
    salary?: number;
    /** Optional avatar URL (`UserResource.profilePictureUrl`). */
    profilePictureUrl?: string;
    /** Nested mailing address (`UserResource.address`); user editor only. */
    address?: Address;
}
