import Input from "../util/TextInput";
import { useForm, type SubmitHandler } from "react-hook-form";
import { ErrorMessage } from "../util/TextInput";
import { SubmitButton } from "../util/Button";
import { useNavigate } from "react-router";
import { Card2, CardBody } from "../util/card/Card2";
import { CardHeader } from "../util/card/CardHeader";

type FormFields = {
  password: string;
  confirmPassword: string;
  email: string;
};

type RegistrationProblem = {
  title?: string;
  errors?: Record<string, string[]>;
};

const PWD_REGEX = /^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[!@#$%.]).{8,24}$/;

const SignUp = () => {
  const {
    register,
    handleSubmit,
    setError,
    clearErrors,
    getValues,
    formState: { errors, isSubmitting },
  } = useForm<FormFields>();

  const onSubmit: SubmitHandler<FormFields> = async (data: FormFields) => {
    clearErrors("root.serverError");

    try {
      const response = await fetch("/auth/register", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "omit",
        body: JSON.stringify({
          email: String(data.email ?? "").trim(),
          password: String(data.password ?? ""),
        }),
      });

      if (!response.ok) {
        const problem: RegistrationProblem | null = await response
          .json()
          .catch(() => null);

        if (problem?.errors?.DuplicateUserName?.length) {
          setError("email", {
            type: "custom",
            message: "Email is already taken.",
          });
        } else {
          const message = Object.values(problem?.errors ?? {})
            .flat()
            .join(" ");

          setError("root.serverError", {
            type: "custom",
            message:
              message || "Could not create the account. Please try again.",
          });
        }
        return;
      }

      // navigate to create page
      nav("/login", { state: { accountCreated: true } });
    } catch {
      setError("root.serverError", {
        type: "custom",
        message: "Could not reach the server, try again later.",
      });
    }
  };

  const nav = useNavigate();
  const serverError = errors?.root?.serverError;

  return (
    <div className="flex flex-1 items-center justify-center">
      <Card2 className="w-110">
        <CardHeader
          title="Sign up"
          description="Enter your details to sign up."
          size="lg"
        />
        <CardBody>
          <form
            className="flex flex-col gap-3"
            onSubmit={handleSubmit(onSubmit)}
          >
            <Input
              registration={register("email", {
                required: "Enter an email adress",
                pattern: {
                  value: /^[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}$/i,
                  message: "Enter a valid email adress",
                },
              })}
              errorContent={
                errors?.email?.message || (serverError?.message ? " " : "")
              }
              labelContent={"Email"}

              // required
            />
            <Input
              type="password"
              registration={register("password", {
                required: "Enter a password",
                pattern: {
                  value: PWD_REGEX,
                  message:
                    "Use 8–24 characters with at least one uppercase letter, one lowercase letter, one number, and one of !@#$%.",
                },
              })}
              errorContent={
                errors?.password?.message || (serverError?.message ? " " : "")
              }
              labelContent={"Password"}
            />

            <Input
              type="password"
              registration={register("confirmPassword", {
                validate: (val: string) => {
                  if (errors?.password) return;

                  if (getValues("password") && !val) {
                    return "Confirm your password";
                  }

                  if (getValues("password") && getValues("password") != val) {
                    return "Password does not match";
                  }
                },
              })}
              errorContent={
                errors?.confirmPassword?.message ||
                (serverError?.message ? " " : "")
              }
              labelContent={"Confirm Password"}
            />
            <SubmitButton
              disabled={isSubmitting}
              text={isSubmitting ? "Creating account..." : "Sign up"}
              className="mt-2 py-3!"
            />
          </form>
        </CardBody>
        {serverError?.message ? (
          <ErrorMessage errorContent={serverError.message} />
        ) : null}
      </Card2>
    </div>
  );
};

export default SignUp;
