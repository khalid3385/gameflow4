import { useState } from "react";
import type { InputHTMLAttributes } from "react";
import type { UseFormRegisterReturn } from "react-hook-form";

type FormCard = InputHTMLAttributes<HTMLInputElement> & {
  labelContent: string;
  errorContent?: string;
  className?: string;
  containerClassName?: string;
  registration?: Partial<UseFormRegisterReturn>; // react hook form registration
};

const Input = ({
  labelContent,
  errorContent = "",
  type = "text",
  className,
  containerClassName,
  registration,
  ...rest
}: FormCard) => {
  const [value, setValue] = useState<string>();
  const final_class =
    (className || " ") +
    ` h-13 border border-1 border-context-border  peer autofill:shadow-[inset_0_0_0px_1000px_#ffff] bg-white!  px-3
    ${errorContent && "border-red-400! "} rounded-xl py-2 `;

  // react hook form properties
  const rhfRef = registration?.ref;
  const rhfOnChange = registration?.onChange;
  const rhfName = registration?.name;

  return (
    <div className={"flex flex-col relative group mt-2 " + containerClassName}>
      <input
        name={rhfName}
        ref={(element) => {
          rhfRef?.(element);
        }}
        {...rest}
        type={type}
        onChange={(e) => {
          setValue(e.target.value);
          rhfOnChange?.(e);
          rest.onChange?.(e);
        }}
        placeholder=" "
        className={final_class}
      />
      {labelContent && (
        <label
          className={`pointer-events-none mb-1 
          absolute rounded px-1 bg-white 
          ${value ? "left-1.5 -top-2.75 text-[smaller] border-1 border-context-border " : "top-3.25 left-3 peer-not-focus:opacity-60 "}
          
          peer-focus:-top-2.75 peer-focus:left-1.5 peer-focus:border  peer-focus:text-[smaller] 
          ${errorContent ? `peer-focus:text-red-400 ${value && "text-red-400 border-red-400"} ` : " peer-focus:text-blue-700 peer-focus:border-blue-700 "} 
          transition-[top,left,font-size] duration-150`}
        >
          {labelContent}
        </label>
      )}
      {errorContent?.trim() && <ErrorMessage errorContent={errorContent} />}
    </div>
  );
};

export const ErrorMessage = ({ errorContent }: { errorContent: string }) => {
  return (
    <div className="flex items-center gap-1.5">
      {/* <div className="rounded-full bg-red-200 text-red-400  w-3.5 h-3.5 flex items-center justify-center">
            <p className="text-[0.6rem] font-medium">!</p>
          </div> */}
      <p className="text-red-400 mt-0.5 text-[smaller]">{errorContent}</p>
      <p>&nbsp;</p>
    </div>
  );
};

export default Input;

// old
// type FormCard = InputHTMLAttributes<HTMLInputElement> & {
//   labelContent: string;
//   errorContent: string;
//   className?: string;
//   placeHolder?: string;

// };

// const TextInput = ({ labelContent, errorContent, className,  ...rest }: FormCard) => {
//   let final_class =
//     (className || " ") +
//     ` h-11 border border-1 border-neutral-300
//     ${errorContent && "border-red-400! bg-red-100! outline-red-400"}`;

//   if (!final_class.includes("px") && !final_class.includes("p-"))
//     final_class += " px-3";
//   if (!final_class.includes("py") && !final_class.includes("p-"))
//     final_class += " py-1.5";
//   if (!final_class.includes("rounded")) final_class += " rounded-md ";

//   return (
//     <div className="flex flex-col">
//       {labelContent && (
//         <label className="mb-1 opacity-80 text-[smaller]">{labelContent}</label>
//       )}
//       <input {...rest} className={final_class} />
//       {errorContent && (
//         <ErrorMessage errorContent={errorContent}/>
//       )}
//     </div>
//   );
// };

// export const ErrorMessage = ({errorContent}: {errorContent: string}) => {
//   return (
//     <div className="flex items-center gap-1.5">
//           {/* <div className="rounded-full bg-red-200 text-red-400  w-3.5 h-3.5 flex items-center justify-center">
//             <p className="text-[0.6rem] font-medium">!</p>
//           </div> */}
//           <p className="text-red-400 mt-0.5 text-[smaller]">{errorContent}</p>
//         </div>
//   );
// }

// export default TextInput;
