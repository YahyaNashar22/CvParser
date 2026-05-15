import argparse
import json
import os
import re
import sys
from typing import List, Dict, Any

import fitz #PyMuPDF
from docx import Document
from rapidfuzz import fuzz


def extract_text_from_pdf(file_path: str) -> str:
        text_parts = []

        with fitz.open(file_path) as doc:
                for page in doc:
                        text_parts.append(page.get_text())

        return "\n".join(text_parts)



def extract_text_from_docx(file_path: str) -> str:
        document = Document(file_path)
        paragraphs = [p.text for p in document.paragraphs]
        return "\n".join(paragraphs)


def extract_text_from_txt(file_path: str) -> str:
        with open(file_path, "r", encoding="utf-8", errors="ignore") as file:
                return file.read()


def extract_text(file_path: str) -> str:
        extension = os.path.splitext(file_path)[1].lower()

        if extension == ".pdf":
                return extract_text_from_pdf(file_path)

        if extension == ".docx":
                return extract_text_from_docx(file_path)

        if extension == ".txt":
                return extract_text_from_txt(file_path)

        raise ValueError(f"Unsupported file type: {extension}")


def normalize_text(text: str) -> str:
        text = text.lower()
        text = re.sub(r"\s+", " ", text)
        return text.strip()


def extract_email(text: str) -> str:
        match = re.search(r"[\w\.-]+@[\w\.-]+\.\w+", text)
        return match.group(0) if match else ""



def extract_phone(text: str) -> str:
         match = re.search(r"(\+?\d[\d\s\-\(\)]{7,}\d)", text)
         return match.group(0).strip() if match else ""



def guess_candidate_name(file_path: str, text: str) -> str:
         
         # Simple V1 name detection:
         # 1. Try first non-empty line from CV.
         # 2. Fallback to filename.
         

        lines = [line.strip() for line in text.splitlines() if line.strip()]

        if lines:
                first_line = lines[0]

                if len(first_line) <= 80 and not "@" in first_line:
                        return first_line

        filename = os.path.basename(file_path)
        name_without_extension = os.path.splitext(filename)[0]
        return name_without_extension.replace("_", " ").replace("-", " ")



def parse_years_of_experience(text: str) -> int:

        # V1 heuristic:
        # Finds phrases like:
        # - 3 years experience
        # - 5+ years
        # - 2 years of professional experience

        patterns = [
                   r"(\d+)\+?\s+years?\s+of\s+experience",
                   r"(\d+)\+?\s+years?\s+experience",
                   r"(\d+)\+?\s+yrs?\s+experience",
        ]

        found_years = []

        for pattern in patterns:
                matches = re.findall(pattern, text.lower())
                for match in matches:
                        try:
                                found_years.append(int(match))
                        except ValueError:
                                pass

        return max(found_years) if found_years else 0



def skill_match_score(skill: str, text: str) -> int:

        # Returns a fuzzy score from 0 to 100.
        # Exact presence is best.
        # Fuzzy partial matching helps with variations.

        skill_normalized = skill.lower().strip()

        if not skill_normalized:
                return 0

        if skill_normalized in text:
                return 100

        return fuzz.partial_ratio(skill_normalized, text)



def find_matched_skills(skills: List[str], text: str, threshold: int = 85) -> List[str]:
        matched = []

        for skill in skills:
                score = skill_match_score(skill, text)

                if score >= threshold:
                        matched.append(skill)

                return matched



def calculate_score(
        required_skills: List[str],
        nice_to_have_skills: List[str],
        matched_required: List[str],
        matched_nice_to_have: List[str],
        years_of_experience: int,
        minimum_years_experience: int
 ) -> Dict[str, Any]:

         required_score = 0
         nice_score = 0
         experience_score = 0


         if required_skills:
                 required_score = (len(matched_required) / len(required_skills)) * 60

         if nice_to_have_skills:
                nice_score = (len(matched_nice_to_have) / len(nice_to_have_skills)) * 25

         if minimum_years_experience <= 0:
                experience_score = 15
         else:
                 experience_ratio = min(years_of_experience / minimum_years_experience, 1)
                 experience_score = experience_ratio * 15

         total = required_score + nice_score + experience_score

         return {
                 "totalScore": round(total, 2),
                 "requiredSkillScore": round(required_score,2),
                 "niceToHaveSkillScore":round(nice_score, 2),
                 "experienceScore": round(experience_score, 2)
                 }



def analyze_cv(file_path: str, criteria: Dict[str,Any]) -> Dict[str, Any]:
        raw_text = extract_text(file_path)
        normalized_text = normalize_text(raw_text)

        required_skills = criteria.get("requiredSkills", [])
        nice_to_have_skills = criteria.get("niceToHaveSkills", [])
        minimum_years_experience = int(criteria.get("minimumYearsExperience", 0))

        matched_required = find_matched_skills(required_skills, normalized_text)
        matched_nice_to_have = find_matched_skills(nice_to_have_skills, normalized_text)

        missing_required = [
                skill for skill in required_skills
                if skill not in matched_required
        ]

        years_of_experience = parse_years_of_experience(raw_text)

        score_details = calculate_score(
                required_skills = required_skills,
                nice_to_have_skills = nice_to_have_skills,
                matched_required = matched_required,
                matched_nice_to_have = matched_nice_to_have,
                years_of_experience = years_of_experience,
                minimum_years_experience = minimum_years_experience
                )


        return {
                "filePath": file_path,
                "fileName": os.path.basename(file_path),
                "candidateName": guess_candidate_name(file_path, raw_text),
                "email": extract_email(raw_text),
                "phone": extract_phone(raw_text),
                "yearsOfExperience": years_of_experience,
                "matchedRequiredSkills": matched_required,
                "missingRequiredSkills": missing_required,
                "matchedNiceToHaveSkills": matched_nice_to_have,
                "totalScore": score_details["totalScore"],
                "requiredSkillScore": score_details["requiredSkillScore"],
                "niceToHaveSkillScore": score_details["niceToHaveSkillScore"],
                "experienceScore": score_details["experienceScore"],
                "error": ""
                }



def main() -> None:
        parser = argparse.ArgumentParser(description = "CV Parser Engine")
        parser.add_argument("--input", required=True, help = "Path to request JSON file")
        args = parser.parse_args()

        try:
                with open(args.input, "r", encoding = "utf-8") as file:
                        request = json.load(file)

                file_paths = request.get("filePaths", {})
                criteria = request.get("criteria", {})

                results = []

                for file_path in file_paths:
                        try:
                                result = analyze_cv(file_path, criteria)
                                results.append(result)
                        except Exception as ex:
                                results.append({
                                        "filePath": file_path,
                                        "fileName": os.path.basename(file_path),
                                        "candidateName": "",
                                        "email":"",
                                        "phone": "",
                                        "yearsOfExperience": 0,
                                        "matchedRequiredSkills": [],
                                        "missingRequiredSkills": [],
                                        "matchedNiceToHaveSkills": [],
                                        "totalScore": 0,
                                        "requiredSkillScore": 0,
                                        "niceToHaveSkillScore": 0,
                                        "experienceScore": 0,
                                        "error": str(ex)
                                        })

                        results.sort(key=lambda item: item["totalScore"], reverse=True)

                        response = {
                                "success": True,
                                "results": results
                                }

                        print(json.dumps(response, ensure_ascii=False))

        except Exception as ex:
                response = {
                        "success": False,
                        "error": str(ex),
                        "results": []
                        }

                print(json.dumps(response, ensure_ascii=False))
                sys.exit(1)



if __name__ == "__main__":
        main()


